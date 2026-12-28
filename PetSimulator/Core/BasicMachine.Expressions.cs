using System.Globalization;
using System.Text;

namespace PetSimulator.Core;

public readonly struct Value
{
    public readonly double N;
    public readonly string? S;
    public Value(double n) => N = n;
    public Value(string s) => S = s;
    public bool IsString => S != null;
}

public sealed partial class BasicMachine
{
    enum VarType { Number, Integer, String }

    sealed class BasicArray
    {
        public required int[] Sizes;            // highest subscript + 1 for each dimension
        public required Value[] Items;
    }

    readonly record struct Variable(int Key, VarType Type, BasicArray? Array, int Index);

    sealed record Function(byte[] Code, int Pos, int Parameter);

    readonly Dictionary<int, Value> _scalars = [];
    readonly Dictionary<int, BasicArray> _arrays = [];
    readonly Dictionary<int, Function> _functions = [];
    int _arrayBytes, _stringBytes, _fnDepth;
    uint _seed;
    int _status;                                // ST

    void ClearVariables()
    {
        _scalars.Clear();
        _arrays.Clear();
        _functions.Clear();
        _arrayBytes = _stringBytes = 0;
        _stack.Clear();
        _cont = null;
        RestoreData();
    }

    // ----- Numbers -----

    /// <summary>Rounds to the 32 bit mantissa and the range of the PET's five byte numbers.</summary>
    static double Round(double x)
    {
        if (x == 0) return 0;
        if (!double.IsFinite(x)) throw new BasicException("OVERFLOW");
        long bits = BitConverter.DoubleToInt64Bits(x) + (1L << 20);
        x = BitConverter.Int64BitsToDouble(bits & ~((1L << 21) - 1));
        double a = Math.Abs(x);
        if (a >= 1.7014118346046923e38) throw new BasicException("OVERFLOW");
        return a < 2.938735877055719e-39 ? 0 : x;
    }

    /// <summary>Formats like PRINT: a blank or minus sign, nine digits, and E notation outside .01 to 999999999.</summary>
    public static string FormatNumber(double x)
    {
        if (x == 0) return " 0";
        string sign = x < 0 ? "-" : " ";
        string s = Math.Abs(x).ToString("E8", CultureInfo.InvariantCulture);     // d.ddddddddE+ddd
        string digits = (s[0] + s[2..10]).TrimEnd('0');
        int exp = int.Parse(s.AsSpan(11), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture);
        if (exp is >= 9 or < -2)
            return sign + digits[0] + (digits.Length > 1 ? "." + digits[1..] : "") + "E" + (exp < 0 ? "-" : "+") + Math.Abs(exp).ToString("00");
        if (exp < 0) return sign + "." + new string('0', -exp - 1) + digits;
        return sign + (digits.Length <= exp + 1 ? digits.PadRight(exp + 1, '0') : digits[..(exp + 1)] + "." + digits[(exp + 1)..]);
    }

    /// <summary>Reads the number at the start of a string, ignoring spaces, as VAL and INPUT do.</summary>
    static double ParseNumber(string s, out bool complete)
    {
        s = s.Replace(" ", "");
        int i = 0;
        if (i < s.Length && s[i] is '+' or '-' ) i++;
        int digits = i;
        while (i < s.Length && char.IsAsciiDigit(s[i])) i++;
        if (i < s.Length && s[i] == '.')
        {
            i++;
            while (i < s.Length && char.IsAsciiDigit(s[i])) i++;
        }
        bool any = s.AsSpan(digits, i - digits).ContainsAnyInRange('0', '9');
        int mantissa = i;
        if (i < s.Length && s[i] == 'E')
        {
            int e = i + 1;
            if (e < s.Length && s[e] is '+' or '-') e++;
            int first = e;
            while (e < s.Length && char.IsAsciiDigit(s[e])) e++;
            i = e;
            if (e > first) mantissa = e;
        }
        complete = i == s.Length;
        return any ? Round(double.Parse(s.AsSpan(0, mantissa), NumberStyles.Float, CultureInfo.InvariantCulture)) : 0;
    }

    double NumberLiteral()
    {
        var sb = new StringBuilder();
        bool point = false;
        for (;;)
        {
            byte c = Cur;
            if (c is >= (byte)'0' and <= (byte)'9') sb.Append((char)c);
            else if (c == '.' && !point) { point = true; sb.Append('.'); }
            else break;
            _pos++;
        }
        if (Cur == 'E')
        {
            int back = _pos++;
            var exp = new StringBuilder("E");
            if (Cur == Tok.Minus) { exp.Append('-'); _pos++; }
            else if (Cur == Tok.Plus) _pos++;
            while (Cur is >= (byte)'0' and <= (byte)'9') exp.Append((char)_code[_pos++]);
            if (char.IsAsciiDigit(exp[^1])) sb.Append(exp);
            else _pos = back;                           // a word that starts with E, not an exponent
        }
        string s = sb.ToString();
        return s is "." ? 0 : Round(double.Parse(s, NumberStyles.Float, CultureInfo.InvariantCulture));
    }

    // ----- Expressions -----

    double Number()
    {
        var v = Expression();
        return v.IsString ? throw Mismatch() : v.N;
    }

    string String() => Expression().S ?? throw Mismatch();

    int IntegerIn(int min, int max)
    {
        double d = Math.Floor(Number());
        return d < min || d > max ? throw Illegal() : (int)d;
    }

    int ByteValue() => IntegerIn(0, 255);

    static int Bits(double d)
    {
        d = Math.Floor(d);
        return d is < -32768 or > 32767 ? throw Illegal() : (int)d;
    }

    static double Num(Value v) => v.IsString ? throw Mismatch() : v.N;

    static int Precedence(byte token) => token switch
    {
        Tok.Or => 1,
        Tok.And => 2,
        Tok.Gt or Tok.Eq or Tok.Lt => 4,
        Tok.Plus or Tok.Minus => 5,
        Tok.Mul or Tok.Div => 6,
        Tok.Pow => 8,
        _ => 0,
    };

    // NOT binds at 3, and a leading minus at 7: below the power sign but above multiplication
    Value Expression(int min = 0)
    {
        var left = Factor();
        for (;;)
        {
            byte op = Cur;
            int p = Precedence(op);
            if (p == 0 || p <= min) return left;
            _pos++;
            if (p == 4)
            {
                int wanted = Relation(op);
                while (Precedence(Cur) == 4)
                {
                    int more = Relation(Cur);
                    if ((wanted & more) != 0) throw Syntax();
                    wanted |= more;
                    _pos++;
                }
                var other = Expression(p);
                if (left.IsString != other.IsString) throw Mismatch();
                int cmp = left.IsString ? string.CompareOrdinal(left.S, other.S) : left.N.CompareTo(other.N);
                left = new((wanted & (cmp > 0 ? 1 : cmp == 0 ? 2 : 4)) != 0 ? -1 : 0);
                Tick(300);
                continue;
            }
            var right = Expression(p);
            Tick(op switch { Tok.Mul or Tok.Div => 2500, Tok.Pow => 45000, _ => 600 });
            if (op == Tok.Plus && left.IsString)
            {
                string s = left.S + (right.S ?? throw Mismatch());
                left = s.Length > 255 ? throw new BasicException("STRING TOO LONG") : new(s);
                continue;
            }
            double a = Num(left), b = Num(right);
            left = new(op switch
            {
                Tok.Or => Bits(a) | Bits(b),
                Tok.And => Bits(a) & Bits(b),
                Tok.Plus => Round(a + b),
                Tok.Minus => Round(a - b),
                Tok.Mul => Round(a * b),
                Tok.Div => b == 0 ? throw new BasicException("DIVISION BY ZERO") : Round(a / b),
                _ => Power(a, b),
            });
        }

        static int Relation(byte t) => t == Tok.Gt ? 1 : t == Tok.Eq ? 2 : 4;
    }

    static double Power(double a, double b)
    {
        if (b == 0) return 1;
        if (a == 0) return b < 0 ? throw new BasicException("DIVISION BY ZERO") : 0;
        if (a < 0 && b != Math.Floor(b)) throw Illegal();
        return Round(Math.Pow(a, b));
    }

    Value Factor()
    {
        Tick(150);
        byte c = Cur;
        if (c is >= (byte)'0' and <= (byte)'9' or (byte)'.') { Tick(200); return new(NumberLiteral()); }
        if (c is >= (byte)'A' and <= (byte)'Z') { Tick(250); return Get(ParseVariable()); }
        _pos++;
        switch (c)
        {
            case (byte)'"':
                int start = _pos;
                while (_code[_pos] != 0 && _code[_pos] != '"') _pos++;
                string s = Encoding.Latin1.GetString(_code, start, _pos - start);
                if (_code[_pos] == '"') _pos++;
                return new(s);
            case (byte)'(':
                var v = Expression();
                Expect(')');
                return v;
            case Tok.Minus: return new(0 - Num(Expression(7)));
            case Tok.Plus: return new(Num(Expression(7)));
            case Tok.Not: return new(~Bits(Num(Expression(3))));
            case Tok.Pi: return new(Round(Math.PI));
            case Tok.Fn: return CallFunction();
            case >= Tok.Sgn and <= Tok.Mid: return BuiltIn(c);
        }
        _pos--;
        throw Syntax();
    }

    Value BuiltIn(byte f)
    {
        Tick(400);
        Expect('(');
        Value result;
        if (f is Tok.Left or Tok.Right or Tok.Mid)
        {
            string s = String();
            Expect(',');
            int n = ByteValue();
            if (f == Tok.Mid)
            {
                int len = Accept((byte)',') ? ByteValue() : 255;
                if (n == 0) throw Illegal();
                result = new(n > s.Length ? "" : s.Substring(n - 1, Math.Min(len, s.Length - n + 1)));
            }
            else result = new(n >= s.Length ? s : f == Tok.Left ? s[..n] : s[^n..]);
        }
        else
        {
            var v = Expression();
            result = f switch
            {
                Tok.Len => new((v.S ?? throw Mismatch()).Length),
                Tok.Asc => new((v.S ?? throw Mismatch()) is { Length: > 0 } s ? s[0] : throw Illegal()),
                Tok.Val => new(ParseNumber(v.S ?? throw Mismatch(), out _)),
                Tok.Str => new(FormatNumber(Num(v))),
                Tok.Chr => new(((char)Limit(Num(v), 255)).ToString()),
                Tok.Fre => new(FreeBytes),
                Tok.Pos => new(_output == null ? Screen.LogicalCol : 0),
                Tok.Usr => throw new BasicException("NO MACHINE CODE"),
                _ => new(Maths(f, Num(v))),
            };
        }
        Expect(')');
        return result;
    }

    static int Limit(double d, int max) => Math.Floor(d) is var n && (n < 0 || n > max) ? throw Illegal() : (int)n;

    double Maths(byte f, double x)
    {
        switch (f)
        {
            case Tok.Sgn: return Math.Sign(x);
            case Tok.Int: return Math.Floor(x);
            case Tok.Abs: return Math.Abs(x);
            case Tok.Peek: return Peek(Limit(x, 65535));
            case Tok.Rnd: Tick(3000); return Random(x);
        }
        Tick(22000);
        return Round(f switch
        {
            Tok.Sqr => x < 0 ? throw Illegal() : Math.Sqrt(x),
            Tok.Log => x <= 0 ? throw Illegal() : Math.Log(x),
            Tok.Exp => Math.Exp(x),
            Tok.Cos => Math.Cos(x),
            Tok.Sin => Math.Sin(x),
            Tok.Tan => Math.Tan(x),
            _ => Math.Atan(x),
        });
    }

    /// <summary>Negative starts a repeatable series, 0 takes the clock, positive gives the next number.</summary>
    double Random(double x)
    {
        if (x < 0)
        {
            ulong bits = (ulong)BitConverter.DoubleToInt64Bits(x);
            _seed = (uint)(bits >> 32) ^ (uint)bits * 2654435761u;
        }
        else if (x == 0) _seed ^= (uint)_clock.ElapsedTicks;
        // SplitMix style: a simple counter, then well mixed bits
        _seed += 0x9E3779B9;
        uint z = _seed;
        z = (z ^ z >> 16) * 0x21F0AAAD;
        z = (z ^ z >> 15) * 0x735A2D97;
        z ^= z >> 15;
        return z / 4294967296.0;
    }

    Value CallFunction()
    {
        int key = ParseName(out var type);
        if (type != VarType.Number) throw Mismatch();
        Expect('(');
        double argument = Number();
        Expect(')');
        if (!_functions.TryGetValue(key, out var f)) throw new BasicException("UNDEF'D FUNCTION");
        if (++_fnDepth > 12) throw new BasicException("OUT OF MEMORY");
        var (code, pos) = (_code, _pos);
        bool existed = _scalars.TryGetValue(f.Parameter, out var saved);
        _scalars[f.Parameter] = new(argument);
        (_code, _pos) = (f.Code, f.Pos);
        double result = Number();
        if (!AtEnd) throw Syntax();
        (_code, _pos) = (code, pos);
        if (existed) _scalars[f.Parameter] = saved; else _scalars.Remove(f.Parameter);
        _fnDepth--;
        return new(result);
    }

    // ----- Variables -----

    const int KeyTI = 'T' | 'I' << 8, KeyST = 'S' | 'T' << 8, KeyTIString = KeyTI | (int)VarType.String << 16;

    /// <summary>Only the first two characters of a name count.</summary>
    int ParseName(out VarType type)
    {
        byte c = Cur;
        if (c is < (byte)'A' or > (byte)'Z') throw Syntax();
        _pos++;
        int key = c, length = 1;
        for (; Cur is >= (byte)'A' and <= (byte)'Z' or >= (byte)'0' and <= (byte)'9'; _pos++)
            if (length++ == 1) key |= _code[_pos] << 8;
        type = VarType.Number;
        if (Cur == '$') { type = VarType.String; _pos++; }
        else if (Cur == '%') { type = VarType.Integer; _pos++; }
        return key | (int)type << 16;
    }

    Variable ParseVariable()
    {
        int key = ParseName(out var type);
        if (Cur != '(') return new(key, type, null, 0);
        _pos++;
        var subs = new List<int>();
        do subs.Add(IntegerIn(0, 32767)); while (Accept((byte)','));
        Expect(')');
        Tick(500 * subs.Count);
        if (!_arrays.TryGetValue(key, out var array)) array = Dimension(key, type, [.. subs.Select(_ => 11)]);
        if (array.Sizes.Length != subs.Count) throw new BasicException("BAD SUBSCRIPT");
        int index = 0;
        for (int i = 0; i < subs.Count; i++)
        {
            if (subs[i] >= array.Sizes[i]) throw new BasicException("BAD SUBSCRIPT");
            index = index * array.Sizes[i] + subs[i];
        }
        return new(key, type, array, index);
    }

    BasicArray Dimension(int key, VarType type, int[] sizes)
    {
        long count = 1;
        foreach (int s in sizes)
        {
            count *= s;
            if (count > 65535) throw new BasicException("OUT OF MEMORY");
        }
        long bytes = 5 + 2 * sizes.Length + count * (type switch { VarType.Number => 5, VarType.Integer => 2, _ => 3 });
        if (bytes > FreeBytes) throw new BasicException("OUT OF MEMORY");
        _arrayBytes += (int)bytes;
        var items = new Value[count];
        if (type == VarType.String) Array.Fill(items, new Value(""));
        return _arrays[key] = new() { Sizes = sizes, Items = items };
    }

    Value Get(Variable v)
    {
        if (v.Array != null) return v.Array.Items[v.Index];
        switch (v.Key)
        {
            case KeyTI: return new(Jiffies);
            case KeyST: return new(_status);
            case KeyTIString:
                int s = Jiffies / 60;
                return new($"{s / 3600:00}{s / 60 % 60:00}{s % 60:00}");
        }
        return _scalars.TryGetValue(v.Key, out var value) ? value : v.Type == VarType.String ? new("") : default;
    }

    void Set(Variable v, Value value)
    {
        if (value.IsString != (v.Type == VarType.String)) throw Mismatch();
        if (v.Type == VarType.Integer) value = new(Bits(value.N));
        if (v.Array == null)
        {
            if (v.Key is KeyTI or KeyST) throw Syntax();
            if (v.Key == KeyTIString)
            {
                string t = value.S!;
                if (t.Length != 6 || !t.All(char.IsAsciiDigit)) throw Illegal();
                Jiffies = (int)((int.Parse(t[..2]) * 3600L + int.Parse(t[2..4]) * 60 + int.Parse(t[4..])) * 60 % DayJiffies);
                return;
            }
        }
        if (value.IsString)
        {
            _stringBytes += value.S!.Length - (Get(v).S?.Length ?? 0);
            if (FreeBytes < 0) throw new BasicException("OUT OF MEMORY");
        }
        if (v.Array != null) v.Array.Items[v.Index] = value;
        else _scalars[v.Key] = value;
    }
}
