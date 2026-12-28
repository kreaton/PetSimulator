using System.Text;

namespace PetSimulator.Core;

public sealed record ProgramLine(int Number, byte[] Code);

/// <summary>Reads and writes a BASIC program as a plain text file: one numbered line per line of text.</summary>
public static class ProgramText
{
    const string LowerMarker = ";charset=lower";

    public static string Save(IEnumerable<ProgramLine> lines, bool lower)
    {
        var sb = new StringBuilder();
        if (lower) sb.Append(LowerMarker).Append('\n');
        foreach (var line in lines)
            sb.Append(line.Number).Append(' ').Append(Petscii.Encode(Tok.Detokenize(line.Code), lower)).Append('\n');
        return sb.ToString();
    }

    /// <summary>Throws FormatException naming the text line that cannot be read.</summary>
    public static (ProgramLine[] Lines, bool Lower) Load(string text)
    {
        var lines = new SortedDictionary<int, ProgramLine>();
        bool lower = false;
        int row = 0;
        foreach (string raw in text.TrimStart('\uFEFF').ReplaceLineEndings("\n").Split('\n'))
        {
            row++;
            string line = raw.TrimStart();
            if (line.Length == 0) continue;
            if (line[0] is ';' or '#')
            {
                if (line.Trim().Equals(LowerMarker, StringComparison.OrdinalIgnoreCase)) lower = true;
                continue;
            }
            try
            {
                if (Parse(Petscii.Decode(line, lower), lower) is not { } parsed) throw new FormatException("it does not start with a line number (0-63999)");
                if (parsed.Code.Length > 1) lines[parsed.Number] = parsed;
            }
            catch (FormatException e)
            {
                throw new FormatException($"Line {row} of the file cannot be read: {e.Message}.");
            }
        }
        return ([.. lines.Values], lower);
    }

    /// <summary>Splits a PETSCII line in number and code; null if there is no valid number.</summary>
    public static ProgramLine? Parse(string s, bool foldShift = false)
    {
        int i = 0, number = 0;
        bool any = false;
        for (; i < s.Length && (s[i] is >= '0' and <= '9' or ' '); i++)
        {
            if (s[i] == ' ') continue;
            any = true;
            number = number * 10 + s[i] - '0';
            if (number > 63999) return null;
        }
        if (!any) return null;
        var code = Tok.Tokenize(s[i..], foldShift);
        if (code.Length > 251) throw new FormatException("the line is too long");
        return new(number, code);
    }
}
