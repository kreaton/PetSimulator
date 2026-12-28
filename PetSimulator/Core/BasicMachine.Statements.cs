using System.Text;

namespace PetSimulator.Core;

public sealed partial class BasicMachine
{
    sealed class Frame
    {
        public bool IsFor;
        public int Line, Pos;
        public byte[] Code = [];
        public int Key;
        public double Limit, Step;
    }

    readonly List<Frame> _stack = [];

    void Statement()
    {
        Tick(400);
        byte c = Cur;
        if (c is >= (byte)'A' and <= (byte)'Z') { Assign(); return; }
        _pos++;
        switch (c)
        {
            case Tok.Let: Assign(); break;
            case Tok.Print: Print(_output); break;
            case Tok.PrintN: PrintFile(); break;
            case Tok.If: If(); break;
            case Tok.For: For(); break;
            case Tok.Next: Next(); break;
            case Tok.Goto: Goto(); break;
            case Tok.Go: Expect(Tok.To); Goto(); break;
            case Tok.Gosub: Push(false); Goto(); break;
            case Tok.Return: Return(); break;
            case Tok.On: On(); break;
            case Tok.Rem: SkipLine(); break;
            case Tok.Data: SkipStatement(); break;
            case Tok.Read: Read(); break;
            case Tok.Restore: RestoreData(); break;
            case Tok.Input: Input(); break;
            case Tok.InputN: InputFile(); break;
            case Tok.Get: GetKey(); break;
            case Tok.Dim: Dim(); break;
            case Tok.Def: Def(); break;
            case Tok.Poke:
                int address = IntegerIn(0, 65535);
                Expect(',');
                Poke(address, ByteValue());
                break;
            case Tok.Wait: Wait(); break;
            case Tok.End:
                if (!AtEnd) throw Syntax();
                Halt();
                break;
            case Tok.Stop:
                if (!AtEnd) throw Syntax();
                Halt();
                ShowBreak();
                break;
            case Tok.Cont:
                if (_line >= 0 || _cont is not { } cont || cont.Line >= _program.Length) throw new BasicException("CAN'T CONTINUE");
                JumpTo(cont.Line);
                _pos = cont.Pos;
                break;
            case Tok.Run:
                int from = 0;
                if (!AtEnd) from = FindLine(LineNumber());
                ClearVariables();
                CloseAll();
                JumpTo(from);
                break;
            case Tok.New:
                if (!AtEnd) throw Syntax();
                NewProgram();
                _line = -1;
                Running = false;
                break;
            case Tok.Clr:
                if (!AtEnd) throw Syntax();
                CloseAll();
                ClearVariables();
                break;
            case Tok.List: List(); break;
            case Tok.Load: Load(); break;
            case Tok.Save: Save(); break;
            case Tok.Verify: Verify(); break;
            case Tok.Open: Open(); break;
            case Tok.Close: Close(); break;
            case Tok.Cmd:
                _output = OutputFile(ByteValue());
                if (Accept((byte)',')) Print(_output);
                break;
            case Tok.Sys:
                if (IntegerIn(0, 65535) == 64790) throw new ResetException();
                throw new BasicException("NO MACHINE CODE");
            default: _pos--; throw Syntax();
        }
    }

    void Halt()
    {
        if (_line >= 0) _cont = (_line, _pos);
        Running = false;
    }

    void Assign()
    {
        var v = ParseVariable();
        Expect(Tok.Eq);
        Set(v, Expression());
        Tick(300);
    }

    // ----- Flow -----

    int LineNumber()
    {
        int n = 0;
        while (Cur is >= (byte)'0' and <= (byte)'9')
        {
            n = n * 10 + _code[_pos++] - '0';
            if (n > 63999) throw Syntax();
        }
        return n;
    }

    int FindLine(int number)
    {
        int i = IndexOf(number);
        Tick(25 * Math.Abs(i));
        return i >= 0 ? i : throw new BasicException("UNDEF'D STATEMENT");
    }

    void Goto() => JumpTo(FindLine(LineNumber()));

    void Push(bool isFor)
    {
        // The PET's stack has room for ten nested loops or 26 nested subroutines
        int used = 0;
        foreach (var f in _stack) used += f.IsFor ? 18 : 7;
        if (used + (isFor ? 18 : 7) > 186) throw new BasicException("OUT OF MEMORY");
        _stack.Add(new() { IsFor = isFor, Line = _line, Pos = _pos, Code = _code });
    }

    void Return()
    {
        int i = _stack.FindLastIndex(f => !f.IsFor);
        if (i < 0) throw new BasicException("RETURN WITHOUT GOSUB");
        Resume(_stack[i]);
        _stack.RemoveRange(i, _stack.Count - i);
        SkipStatement();
    }

    void Resume(Frame f) => (_line, _pos, _code) = (f.Line, f.Pos, f.Code);

    void If()
    {
        bool yes = Number() != 0;
        if (Cur != Tok.Goto) Expect(Tok.Then);
        if (!yes) { SkipLine(); return; }
        if (Cur is >= (byte)'0' and <= (byte)'9') Goto();
        else if (!AtEnd) Statement();
    }

    void On()
    {
        int n = ByteValue();
        bool gosub = Cur == Tok.Gosub;
        if (Accept(Tok.Go)) Expect(Tok.To);
        else if (gosub) _pos++;
        else Expect(Tok.Goto);
        for (int i = 1; ; i++)
        {
            int number = LineNumber();
            if (i == n)
            {
                if (gosub) Push(false);
                JumpTo(FindLine(number));
                return;
            }
            if (!Accept((byte)',')) return;
        }
    }

    void For()
    {
        var v = ParseVariable();
        if (v.Array != null || v.Type != VarType.Number) throw Syntax();
        Expect(Tok.Eq);
        Set(v, Expression());
        Expect(Tok.To);
        double limit = Number(), step = Accept(Tok.Step) ? Number() : 1;
        int i = FindFor(v.Key);
        if (i >= 0) _stack.RemoveRange(i, _stack.Count - i);
        Push(true);
        var f = _stack[^1];
        (f.Key, f.Limit, f.Step) = (v.Key, limit, step);
    }

    /// <summary>Looks for an active loop, but not past the current subroutine. Key 0 is any variable.</summary>
    int FindFor(int key)
    {
        for (int i = _stack.Count - 1; i >= 0 && _stack[i].IsFor; i--)
            if (key == 0 || _stack[i].Key == key) return i;
        return -1;
    }

    void Next()
    {
        do
        {
            int key = AtEnd ? 0 : ParseName(out _);
            int i = FindFor(key);
            if (i < 0) throw new BasicException("NEXT WITHOUT FOR");
            _stack.RemoveRange(i + 1, _stack.Count - i - 1);
            var f = _stack[i];
            Tick(700);
            double value = Round((_scalars.TryGetValue(f.Key, out var old) ? old.N : 0) + f.Step);
            _scalars[f.Key] = new(value);
            if (value.CompareTo(f.Limit) != Math.Sign(f.Step)) { Resume(f); return; }
            _stack.RemoveAt(i);
        } while (Accept((byte)','));
    }

    // ----- DATA -----

    int _dataLine, _dataPos;                    // _dataPos -1: look for the next DATA from the start of _dataLine

    void RestoreData() => (_dataLine, _dataPos) = (0, -1);

    void Read()
    {
        do
        {
            var v = ParseVariable();
            string item = NextData();
            if (v.Type == VarType.String) { Set(v, new(item)); continue; }
            double d = ParseNumber(item, out bool ok);
            if (!ok)
            {
                _errorLine = _program[_dataLine].Number;
                throw Syntax();
            }
            Set(v, new(d));
        } while (Accept((byte)','));
    }

    string NextData()
    {
        if (_dataPos >= 0 && _dataLine < _program.Length && _program[_dataLine].Code[_dataPos] == ',') _dataPos++;
        else FindData();
        var code = _program[_dataLine].Code;
        string item = Item(code, ref _dataPos);
        if (code[_dataPos] is not (0 or (byte)',' or (byte)':'))
        {
            _errorLine = _program[_dataLine].Number;
            throw Syntax();
        }
        return item;
    }

    void FindData()
    {
        for (; _dataLine < _program.Length; _dataLine++, _dataPos = -1)
        {
            var code = _program[_dataLine].Code;
            int p = Math.Max(_dataPos, 0);
            while (code[p] != 0)
            {
                while (code[p] is (byte)' ' or (byte)':') p++;
                if (code[p] == Tok.Data) { _dataPos = p + 1; return; }
                bool quote = false;
                for (; code[p] != 0 && (quote || code[p] != ':'); p++)
                {
                    if (code[p] == '"') quote = !quote;
                    // IF A THEN DATA is legal, and REM hides the rest of the line
                    if (!quote && code[p] == Tok.Rem) { while (code[p + 1] != 0) p++; }
                }
            }
        }
        throw new BasicException("OUT OF DATA");
    }

    /// <summary>One comma separated item, quoted or not, from DATA or from typed input.</summary>
    static string Item(byte[] code, ref int p)
    {
        while (code[p] == ' ') p++;
        int start = p;
        if (code[p] == '"')
        {
            start = ++p;
            while (code[p] != 0 && code[p] != '"') p++;
            string s = Encoding.Latin1.GetString(code, start, p - start);
            if (code[p] == '"') p++;
            while (code[p] == ' ') p++;
            return s;
        }
        while (code[p] is not (0 or (byte)',' or (byte)':')) p++;
        return Encoding.Latin1.GetString(code, start, p - start);
    }

    // ----- Output -----

    DataFile? _output;                          // set by CMD

    void Out(DataFile? file, string s)
    {
        if (file != null) { file.Write(s, Screen.LowerCase); return; }
        foreach (char c in s)
        {
            Keyboard.Check();
            Tick(120);
            if (c == '\r') Tick(3000);
            Screen.Write(c);
        }
    }

    void Print(DataFile? file)
    {
        bool newLine = true;
        while (!AtEnd)
        {
            newLine = false;
            byte c = Cur;
            if (c == ';') { _pos++; continue; }
            if (c == ',')
            {
                _pos++;
                Out(file, new(file == null ? Petscii.Right : ' ', file == null ? 10 - Screen.LogicalCol % 10 : 10));
                continue;
            }
            if (c is Tok.Tab or Tok.Spc)
            {
                _pos++;
                int n = ByteValue();
                Expect(')');
                if (c == Tok.Tab && file == null) n -= Screen.LogicalCol;
                if (n > 0) Out(file, new(file == null ? Petscii.Right : ' ', n));
                continue;
            }
            var v = Expression();
            if (v.IsString) Out(file, v.S!);
            else Out(file, FormatNumber(v.N) + (file == null ? Petscii.Right : ' '));
            newLine = true;
        }
        if (newLine) Out(file, "\r");
    }

    void List()
    {
        int from = 0, to = 63999;
        if (!AtEnd)
        {
            bool first = Cur != Tok.Minus;
            if (first) from = to = LineNumber();
            if (Accept(Tok.Minus)) to = AtEnd ? 63999 : LineNumber();
            if (!AtEnd) throw Syntax();
        }
        foreach (var line in _program)
        {
            if (line.Number < from) continue;
            if (line.Number > to) break;
            Out(_output, $"\r{line.Number} {Tok.Detokenize(line.Code)}");
        }
        if (_output != null) Out(_output, "\r");
        Running = false;
    }

    // ----- Input -----

    void DirectOnly()
    {
        if (_line < 0) throw new BasicException("ILLEGAL DIRECT");
    }

    void Input()
    {
        if (Cur == '"')
        {
            string prompt = Factor().S!;
            Expect(';');
            DirectOnly();
            Out(null, prompt);
        }
        DirectOnly();
        int variables = _pos;
        for (;;)
        {
            _pos = variables;
            Screen.Write("? ");
            if (Fill(InputLine())) return;
            Screen.Write("?REDO FROM START\r");
        }

        bool Fill(byte[]? line)
        {
            int p = 0;
            bool first = true;
            do
            {
                // An empty line stops the program, as on the PET
                if (line == null) { _cont = (_line, _statement); Running = false; return true; }
                var v = ParseVariable();
                if (!first)
                {
                    if (line[p] == ',') p++;
                    else
                    {
                        Screen.Write("?? ");
                        line = InputLine();
                        p = 0;
                        if (line == null) { _cont = (_line, _statement); Running = false; return true; }
                    }
                }
                first = false;
                string item = Item(line, ref p);
                if (line[p] is not (0 or (byte)',' or (byte)':')) return false;
                if (v.Type == VarType.String) Set(v, new(item));
                else
                {
                    double d = ParseNumber(item, out bool ok);
                    if (!ok) return false;
                    Set(v, new(d));
                }
            } while (Accept((byte)','));
            if (line[p] != 0) Screen.Write("?EXTRA IGNORED\r");
            return true;
        }
    }

    byte[]? InputLine()
    {
        Screen.BeginInput();
        string s = ReadLine(false);
        ResyncSpeed();
        return s.Length == 0 ? null : Bytes(s);
    }

    static byte[] Bytes(string s) => Encoding.Latin1.GetBytes(s + "\0");

    void GetKey()
    {
        DataFile? file = null;
        if (Accept((byte)'#'))
        {
            file = InputFileFor(ByteValue());
            Expect(',');
        }
        DirectOnly();
        do
        {
            var v = ParseVariable();
            string s = file != null ? ReadChar(file) : Keyboard.TryTake()?.ToString() ?? "";
            // A program that waits for a key in a tight loop should not use a whole processor core
            if (s.Length == 0 && !PetSpeed) Thread.Sleep(1);
            if (v.Type == VarType.String) Set(v, new(s));
            else
            {
                double d = ParseNumber(s, out bool ok);
                Set(v, ok ? new(d) : throw Syntax());
            }
        } while (Accept((byte)','));
    }

    void Wait()
    {
        int address = IntegerIn(0, 65535);
        Expect(',');
        int mask = ByteValue(), flip = Accept((byte)',') ? ByteValue() : 0;
        while (((Peek(address) ^ flip) & mask) == 0)
        {
            Keyboard.Check();
            Thread.Sleep(1);
        }
        ResyncSpeed();
    }

    // ----- Declarations -----

    void Dim()
    {
        do
        {
            int key = ParseName(out var type);
            if (Cur != '(') { if (!_scalars.ContainsKey(key)) Set(new(key, type, null, 0), type == VarType.String ? new("") : default); continue; }
            _pos++;
            var sizes = new List<int>();
            do sizes.Add(IntegerIn(0, 32767) + 1); while (Accept((byte)','));
            Expect(')');
            if (_arrays.ContainsKey(key)) throw new BasicException("REDIM'D ARRAY");
            Dimension(key, type, [.. sizes]);
        } while (Accept((byte)','));
    }

    void Def()
    {
        Expect(Tok.Fn);
        int key = ParseName(out var type);
        if (type != VarType.Number) throw Mismatch();
        DirectOnly();
        Expect('(');
        int parameter = ParseName(out var parameterType);
        if (parameterType != VarType.Number) throw Mismatch();
        Expect(')');
        Expect(Tok.Eq);
        _functions[key] = new(_code, _pos, parameter);
        SkipStatement();
    }
}
