using System.Text.Json;

namespace PetSimulator;

/// <summary>What the program remembers between runs. Without a file name nothing is written.</summary>
public sealed class Settings
{
    public string TapeFolder { get; set; } = DefaultTapeFolder;
    public string Color { get; set; } = "Green";
    public bool PetSpeed { get; set; } = true;
    public bool Graphics { get; set; }

    string? _file;

    static string DefaultTapeFolder
    {
        get
        {
            string documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            if (documents.Length == 0) documents = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            return Path.Combine(documents, "PET Tapes");
        }
    }

    public static Settings Load()
    {
        string file = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "PetSimulator", "settings.json");
        Settings? s = null;
        try { if (File.Exists(file)) s = JsonSerializer.Deserialize<Settings>(File.ReadAllText(file)); }
        catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException) { }
        s ??= new();
        if (string.IsNullOrWhiteSpace(s.TapeFolder)) s.TapeFolder = DefaultTapeFolder;
        s._file = file;
        return s;
    }

    public void Save()
    {
        if (_file == null) return;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_file)!);
            File.WriteAllText(_file, JsonSerializer.Serialize(this));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }     // only preferences: not worth a message
    }
}
