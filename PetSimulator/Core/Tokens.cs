using System.Text;

namespace PetSimulator.Core;

/// <summary>Keyword tokens, with the same values as Commodore BASIC 2.0.</summary>
public static class Tok
{
    public const byte End = 0x80, For = 0x81, Next = 0x82, Data = 0x83, InputN = 0x84, Input = 0x85, Dim = 0x86, Read = 0x87,
        Let = 0x88, Goto = 0x89, Run = 0x8A, If = 0x8B, Restore = 0x8C, Gosub = 0x8D, Return = 0x8E, Rem = 0x8F, Stop = 0x90,
        On = 0x91, Wait = 0x92, Load = 0x93, Save = 0x94, Verify = 0x95, Def = 0x96, Poke = 0x97, PrintN = 0x98, Print = 0x99,
        Cont = 0x9A, List = 0x9B, Clr = 0x9C, Cmd = 0x9D, Sys = 0x9E, Open = 0x9F, Close = 0xA0, Get = 0xA1, New = 0xA2,
        Tab = 0xA3, To = 0xA4, Fn = 0xA5, Spc = 0xA6, Then = 0xA7, Not = 0xA8, Step = 0xA9, Plus = 0xAA, Minus = 0xAB,
        Mul = 0xAC, Div = 0xAD, Pow = 0xAE, And = 0xAF, Or = 0xB0, Gt = 0xB1, Eq = 0xB2, Lt = 0xB3, Sgn = 0xB4, Int = 0xB5,
        Abs = 0xB6, Usr = 0xB7, Fre = 0xB8, Pos = 0xB9, Sqr = 0xBA, Rnd = 0xBB, Log = 0xBC, Exp = 0xBD, Cos = 0xBE, Sin = 0xBF,
        Tan = 0xC0, Atn = 0xC1, Peek = 0xC2, Len = 0xC3, Str = 0xC4, Val = 0xC5, Asc = 0xC6, Chr = 0xC7, Left = 0xC8,
        Right = 0xC9, Mid = 0xCA, Go = 0xCB, Pi = 0xFF;

    public static readonly string[] Words =
    [
        "END", "FOR", "NEXT", "DATA", "INPUT#", "INPUT", "DIM", "READ", "LET", "GOTO", "RUN", "IF", "RESTORE", "GOSUB", "RETURN",
        "REM", "STOP", "ON", "WAIT", "LOAD", "SAVE", "VERIFY", "DEF", "POKE", "PRINT#", "PRINT", "CONT", "LIST", "CLR", "CMD",
        "SYS", "OPEN", "CLOSE", "GET", "NEW", "TAB(", "TO", "FN", "SPC(", "THEN", "NOT", "STEP", "+", "-", "*", "/", "^", "AND",
        "OR", ">", "=", "<", "SGN", "INT", "ABS", "USR", "FRE", "POS", "SQR", "RND", "LOG", "EXP", "COS", "SIN", "TAN", "ATN",
        "PEEK", "LEN", "STR$", "VAL", "ASC", "CHR$", "LEFT$", "RIGHT$", "MID$", "GO",
    ];

    /// <summary>Turns a PETSCII line (without its line number) into zero-terminated tokens.</summary>
    /// <param name="foldShift">Treat shifted letters outside quotes, REM and DATA as plain ones (for text files in lower-case mode).</param>
    public static byte[] Tokenize(string s, bool foldShift = false)
    {
        var o = new List<byte>(s.Length + 1);
        bool quote = false, data = false;
        for (int i = 0; i < s.Length;)
        {
            char c = s[i];
            if (c == '"') quote = !quote;
            if (quote || c == '"' || c == ' ') { o.Add((byte)c); i++; continue; }
            if (data && c != ':') { o.Add((byte)c); i++; continue; }
            data = false;
            if (c == '?') { o.Add(Print); i++; continue; }
            int n = Match(s, i, foldShift, out byte token);
            if (n > 0)
            {
                o.Add(token);
                i += n;
                if (token == Data) data = true;
                if (token == Rem)
                {
                    while (i < s.Length) o.Add((byte)s[i++]);
                }
                continue;
            }
            c = foldShift ? Fold(c) : c;
            // As on the real machine, a stray graphics character outside quotes is dropped (it would look like a token)
            if (c < 0x80 || c == Pi) o.Add((byte)c);
            i++;
        }
        o.Add(0);
        return [.. o];
    }

    static char Fold(char c) => c is >= '\u00C1' and <= '\u00DA' ? (char)(c - 0x80) : c;

    static int Match(string s, int at, bool fold, out byte token)
    {
        for (int w = 0; w < Words.Length; w++)
        {
            string word = Words[w];
            int k = 0;
            for (; k < word.Length && at + k < s.Length; k++)
            {
                char c = s[at + k];
                if (fold) c = Fold(c);
                if (c == word[k]) continue;
                // Abbreviation: the last typed letter is shifted, as in P shift-O for POKE
                if (k > 0 && c == word[k] + 0x80) { token = (byte)(0x80 + w); return k + 1; }
                break;
            }
            if (k == word.Length) { token = (byte)(0x80 + w); return k; }
        }
        token = 0;
        return 0;
    }

    /// <summary>The PETSCII text of a tokenized line, as LIST shows it.</summary>
    public static string Detokenize(byte[] code)
    {
        var sb = new StringBuilder();
        bool quote = false, data = false, rem = false;
        foreach (byte b in code)
        {
            if (b == 0) break;
            if (b == '"') quote = !quote;
            if (b == ':' && !quote) data = false;
            if (rem || quote || data || b < 0x80 || b == Pi || b - 0x80 >= Words.Length) { sb.Append((char)b); continue; }
            sb.Append(Words[b - 0x80]);
            if (b == Rem) rem = true;
            if (b == Data) data = true;
        }
        return sb.ToString();
    }
}
