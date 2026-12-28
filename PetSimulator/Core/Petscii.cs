using System.Globalization;
using System.Text;

namespace PetSimulator.Core;

/// <summary>
/// Conversions between PETSCII (kept in strings with one char 1-255 per code), screen codes and the readable
/// Unicode text used in saved files, where control codes are written as {CLR}, {DOWN} and so on.
/// </summary>
public static class Petscii
{
    public const char Return = (char)13, ShiftReturn = (char)141, Down = (char)17, Up = (char)145, Right = (char)29, Left = (char)157,
        Home = (char)19, Clear = (char)147, Delete = (char)20, Insert = (char)148, ReverseOn = (char)18, ReverseOff = (char)146, Pi = (char)255;

    public static bool IsControl(int c) => (c & 0x7F) < 0x20;

    public static byte ToScreen(int c) => c switch
    {
        0xFF => 0x5E,
        < 0x20 => (byte)(c | 0x80),
        < 0x40 => (byte)c,
        < 0x60 => (byte)(c - 0x40),
        < 0x80 => (byte)(c - 0x20),
        < 0xA0 => (byte)(c + 0x40),
        < 0xC0 => (byte)(c - 0x40),
        _ => (byte)(c - 0x80),
    };

    /// <summary>Reads a screen code back. Reversed characters inside quotes are control codes.</summary>
    public static char FromScreen(byte sc, bool quoted)
    {
        int c = sc & 0x3F;
        if ((sc & 0x40) != 0) c |= 0x80;
        if (!((sc & 0x80) != 0 && quoted) && (sc & 0x20) == 0) c |= 0x40;
        return (char)(c == 0xDE ? 0xFF : c == 0 ? 0x40 : c);
    }

    // Graphics characters that have an unmistakable Unicode twin: PETSCII 0xC0-0xDF and 0xA0-0xBF. A dot means "use {$xx}".
    const string UniC0 = "─♠......." + "╮╰╯.╲╱.." + "●.♥.╭╳○♣" + ".♦┼.│.◥";
    const string UniA0 = ".▌▄▔▁▏▒▕" + ".◤.├▗└┐▂" + "┌┴┬┤▎▍.." + ".▃.▖▝┘▘▚";

    static readonly Dictionary<int, string> Names = new()
    {
        [Clear] = "CLR", [Home] = "HOME", [Down] = "DOWN", [Up] = "UP", [Left] = "LEFT", [Right] = "RIGHT",
        [ReverseOn] = "RVS ON", [ReverseOff] = "RVS OFF", [Delete] = "DEL", [Insert] = "INST",
    };

    static readonly Dictionary<string, char> Codes = new(StringComparer.OrdinalIgnoreCase)
    {
        ["CLEAR"] = Clear, ["CLR/HOME"] = Clear, ["HOM"] = Home, ["DN"] = Down, ["RGHT"] = Right, ["RT"] = Right, ["LT"] = Left,
        ["RVS"] = ReverseOn, ["RVON"] = ReverseOn, ["REVERSE ON"] = ReverseOn, ["RVOF"] = ReverseOff, ["REVERSE OFF"] = ReverseOff,
        ["OFF"] = ReverseOff, ["DELETE"] = Delete, ["INSERT"] = Insert, ["PI"] = Pi, ["SPACE"] = ' ', ["CRSR DOWN"] = Down,
        ["CRSR UP"] = Up, ["CRSR LEFT"] = Left, ["CRSR RIGHT"] = Right,
    };

    static readonly Dictionary<char, char> FromUnicode = [];
    static readonly string?[] ToUnicode = new string?[256];

    static Petscii()
    {
        foreach (var (code, name) in Names)
        {
            Codes[name] = (char)code;
            ToUnicode[code] = "{" + name + "}";
        }
        for (int i = 0; i < 32; i++)
        {
            if (i < UniC0.Length && UniC0[i] != '.') Map(0xC0 + i, UniC0[i]);
            if (UniA0[i] != '.') Map(0xA0 + i, UniA0[i]);
        }
        Map(Pi, 'π');
        Map(0x5F, '←');
        for (int c = 0x20; c < 0x5F; c++) ToUnicode[c] = ((char)c).ToString();
        FromUnicode['↑'] = '^';
        FromUnicode['_'] = (char)0x5F;
        FromUnicode['“'] = FromUnicode['”'] = '"';
        FromUnicode['‘'] = FromUnicode['’'] = '\'';
        FromUnicode['\u00A0'] = ' ';
        FromUnicode['\t'] = ' ';

        static void Map(int code, char u)
        {
            ToUnicode[code] = u.ToString();
            FromUnicode[u] = (char)code;
        }
    }

    /// <summary>PETSCII to readable text. In lower-case mode letters keep the case the screen shows.</summary>
    public static string Encode(string petscii, bool lower)
    {
        var sb = new StringBuilder(petscii.Length);
        foreach (char c in petscii)
        {
            if (lower && c is >= 'A' and <= 'Z') sb.Append((char)(c + 32));
            else if (lower && c is >= '\u00C1' and <= '\u00DA') sb.Append((char)(c - 0x80));
            else if (c == '\r') sb.Append('\n');
            else sb.Append(ToUnicode[c & 0xFF] ?? "{$" + ((int)c).ToString("X2") + "}");
        }
        return sb.ToString();
    }

    /// <summary>Readable text to PETSCII. Throws FormatException on something the PET has no character for.</summary>
    /// <param name="lenient">Replace unknown characters with '?' instead of failing.</param>
    public static string Decode(string text, bool lower, bool lenient = false)
    {
        var sb = new StringBuilder(text.Length);
        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i];
            if (c == '{')
            {
                int end = text.IndexOf('}', i);
                if (end > 0 && Escape(text[(i + 1)..end]) is { } s) { sb.Append(s); i = end; continue; }
                if (!lenient) throw new FormatException(end > 0 ? $"unknown code {text[i..(end + 1)]}" : "{ without }");
                sb.Append('?');
            }
            else if (c == '\r') { if (i + 1 >= text.Length || text[i + 1] != '\n') sb.Append(Return); }
            else if (c == '\n') sb.Append(Return);
            else if (c is >= 'a' and <= 'z') sb.Append((char)(c - 32));
            else if (c is >= 'A' and <= 'Z') sb.Append(lower ? (char)(c + 0x80) : c);
            else if (FromUnicode.TryGetValue(c, out char p)) sb.Append(p);
            else if (c is >= ' ' and < '_') sb.Append(c);
            else if (lenient) sb.Append('?');
            else throw new FormatException($"the PET has no character '{c}'");
        }
        return sb.ToString();
    }

    // CLR, DOWN 3, 3 DOWN, DOWN*3, $A5
    static string? Escape(string name)
    {
        name = name.Trim();
        if (name.StartsWith('$'))
            return int.TryParse(name.AsSpan(1), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out int hex) && hex is > 0 and < 256 ? ((char)hex).ToString() : null;
        if (Codes.TryGetValue(name, out char code)) return code.ToString();
        int cut = name.LastIndexOfAny([' ', '*']);
        if (cut > 0 && int.TryParse(name.AsSpan(cut + 1), out int n) && n is > 0 and < 256 && Codes.TryGetValue(name[..cut].Trim(), out code)) return new string(code, n);
        cut = name.IndexOfAny([' ', '*']);
        if (cut > 0 && int.TryParse(name.AsSpan(0, cut), out n) && n is > 0 and < 256 && Codes.TryGetValue(name[(cut + 1)..].Trim(), out code)) return new string(code, n);
        return null;
    }
}
