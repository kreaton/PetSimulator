namespace PetSimulator.Core;

/// <summary>The folder that stands in for the cassette tapes. Programs are .bas text files and data files are .seq text files.</summary>
public sealed class TapeFolder(string folder)
{
    public const string ProgramExtension = ".bas", DataExtension = ".seq";

    public string Folder { get; } = folder;

    /// <summary>The path a new file gets. Anything that is not safe in a file name becomes an underscore, so a name cannot leave the folder.</summary>
    public string PathFor(string name, string extension)
    {
        name = Petscii.Encode(name, false).Trim();
        if (name.EndsWith(extension, StringComparison.OrdinalIgnoreCase)) name = name[..^extension.Length];
        var safe = string.Concat(name.Select(c => char.IsAsciiLetterOrDigit(c) || " -_+!()#&'".Contains(c) ? c : '_')).Trim();
        // CON, NUL, COM1 and friends are devices on Windows
        string upper = safe.ToUpperInvariant();
        if (safe.Length == 0 || upper is "CON" or "PRN" or "AUX" or "NUL" || (upper.Length == 4 && upper[..3] is "COM" or "LPT" && char.IsDigit(upper[^1]))) safe += "_";
        return Find(safe, extension) ?? Path.Combine(Folder, safe + extension);
    }

    /// <summary>Finds an existing file. The name may end in * to match the beginning only.</summary>
    public string? Find(string name, string extension)
    {
        name = name.Trim();
        if (name.EndsWith(extension, StringComparison.OrdinalIgnoreCase)) name = name[..^extension.Length];
        bool prefix = name.EndsWith('*');
        if (prefix) name = name[..^1];
        return List(extension).FirstOrDefault(p =>
        {
            string n = Path.GetFileNameWithoutExtension(p);
            return prefix ? n.StartsWith(name, StringComparison.OrdinalIgnoreCase) : n.Equals(name, StringComparison.OrdinalIgnoreCase);
        });
    }

    public string? FindForLoad(string petsciiName, string extension) =>
        Find(petsciiName, extension) ?? (petsciiName.EndsWith('*') ? null : PathFor(petsciiName, extension) is var p && File.Exists(p) ? p : null);

    public IEnumerable<string> List(string extension) => Directory.Exists(Folder)
        ? Directory.EnumerateFiles(Folder, "*" + extension).Order(StringComparer.OrdinalIgnoreCase)
        : [];
}
