using System.Text;

namespace PetSimulator.Core;

/// <summary>An open file: a text file in the tape folder, the screen (device 3), the keyboard (0) or the printer text file (4).</summary>
public sealed class DataFile
{
    public required int Number, Device;
    public string? Path;
    public string? Content;                     // PETSCII, when open for reading
    public int Position;
    public bool Writable;
    public Action<string>? Sink;

    public void Write(string s, bool lower)
    {
        if (Sink != null) Sink(s);
        else File.AppendAllText(Path!, Petscii.Encode(s, lower));
    }
}

public sealed partial class BasicMachine
{
    readonly Dictionary<int, DataFile> _files = [];

    void CloseAll()
    {
        _files.Clear();                         // everything written is already on disk
        _output = null;
        _status = 0;
    }

    // ----- Programs -----

    /// <summary>The optional "name",device,address after LOAD, SAVE and VERIFY.</summary>
    string FileArguments()
    {
        if (AtEnd) return "";
        string name = String();
        for (int i = 0; i < 2 && Accept((byte)','); i++) ByteValue();
        return name;
    }

    string FindProgram(string name)
    {
        string? path;
        if (name.Length == 0)
        {
            path = PickFile?.Invoke(false) ?? throw new BreakException();
            ResyncSpeed();
        }
        else
        {
            Screen.Write($"\rSEARCHING FOR {name}");
            path = Tapes.FindForLoad(StripDrive(name), TapeFolder.ProgramExtension) ?? throw new BasicException("FILE NOT FOUND");
        }
        Screen.Write($"\rFOUND {Petscii.Decode(Path.GetFileNameWithoutExtension(path), false, true)}");
        return path;
    }

    static string StripDrive(string name) => name.IndexOf(':') is >= 0 and var i ? name[(i + 1)..] : name;

    void Load()
    {
        string name = FileArguments();
        bool chain = _line >= 0;
        ProgramLine[] lines;
        bool lower = Screen.LowerCase;
        string? path = null;
        if (name.StartsWith('$')) lines = TapeList();
        else
        {
            path = FindProgram(name);
            Screen.Write(chain ? "\rLOADING\r" : "\rLOADING");
            try { (lines, lower) = ProgramText.Load(File.ReadAllText(path)); }
            catch (FormatException e) { throw new BasicException($"LOAD: {Petscii.Decode(e.Message.TrimEnd('.').ToUpperInvariant(), false, true)}:"); }
        }
        SetLoaded(lines, lower, path);
        if (path == null) Dirty = false;
        if (!chain) { ClearVariables(); Running = false; return; }

        // LOAD inside a program chains: the new program starts at its first line and keeps the variables
        _stack.Clear();
        _functions.Clear();
        RestoreData();
        _cont = null;
        JumpTo(0);
    }

    /// <summary>LOAD"$" gives a list of the tapes as a program in which each line loads one of them.</summary>
    ProgramLine[] TapeList()
    {
        int n = 0;
        return [.. Tapes.List(TapeFolder.ProgramExtension).Take(6000).Select(p =>
            new ProgramLine(n += 10, Tok.Tokenize($"LOAD\"{Petscii.Decode(Path.GetFileNameWithoutExtension(p), false, true).Replace('"', '?')}\"")))];
    }

    void Save()
    {
        string name = FileArguments();
        if (name.StartsWith('@')) name = StripDrive(name);
        string path;
        if (name.Length == 0)
        {
            path = PickFile?.Invoke(true) ?? throw new BreakException();
            ResyncSpeed();
        }
        else
        {
            path = Tapes.PathFor(StripDrive(name), TapeFolder.ProgramExtension);
            // SAVE never asks, so keep the version it replaces
            if (File.Exists(path)) File.Copy(path, path + ".bak", true);
        }
        Screen.Write($"\rWRITING {Petscii.Decode(Path.GetFileNameWithoutExtension(path), false, true)}");
        if (_line >= 0) Screen.Write('\r');
        SaveTo(path);
    }

    void Verify()
    {
        string path = FindProgram(FileArguments());
        Screen.Write("\rVERIFYING");
        bool same;
        try
        {
            var lines = ProgramText.Load(File.ReadAllText(path)).Lines;
            same = lines.Length == _program.Length && lines.Zip(_program).All(p => p.First.Number == p.Second.Number && p.First.Code.AsSpan().SequenceEqual(p.Second.Code));
        }
        catch (FormatException) { same = false; }
        if (!same) throw new BasicException("VERIFY");
        Screen.Write("\rOK\r");
    }

    // ----- Data files -----

    void Open()
    {
        int number = ByteValue(), device = 1, address = 0;
        string name = "";
        if (number == 0) throw Syntax();
        if (Accept((byte)',')) device = ByteValue();
        bool hasAddress = Accept((byte)',');
        if (hasAddress) address = ByteValue();
        if (Accept((byte)',')) name = String();
        if (_files.ContainsKey(number)) throw new BasicException("FILE OPEN");
        if (_files.Count >= 10) throw new BasicException("TOO MANY FILES");

        var file = new DataFile { Number = number, Device = device };
        switch (device)
        {
            case 0: break;
            case 3: file.Writable = true; file.Sink = s => Out(null, s); break;
            case 4 or 5:
                Directory.CreateDirectory(Tapes.Folder);
                (file.Writable, file.Path) = (true, Path.Combine(Tapes.Folder, "PRINTER.txt"));
                break;
            case 1 or 2 or (>= 8 and <= 15):
                OpenDisk(file, name, device >= 8, address);
                break;
            default: throw new BasicException("DEVICE NOT PRESENT");
        }
        _files[number] = file;
        _status = 0;
    }

    void OpenDisk(DataFile file, string name, bool disk, int address)
    {
        char mode = !disk && address > 0 ? 'W' : 'R';
        if (disk)
        {
            // "0:NAME,S,W"
            var parts = name.Split(',');
            name = StripDrive(parts[0]);
            if (parts.Length > 1 && parts[^1].Trim() is "W" or "A" or "WRITE" or "APPEND") mode = parts[^1].Trim()[0];
        }
        if (name.Trim().Length == 0) throw new BasicException("MISSING FILE NAME");
        if (mode == 'R')
        {
            string path = Tapes.FindForLoad(name, TapeFolder.DataExtension) ?? throw new BasicException("FILE NOT FOUND");
            file.Content = Petscii.Decode(File.ReadAllText(path), Screen.LowerCase, true);
            return;
        }
        Directory.CreateDirectory(Tapes.Folder);
        file.Path = Tapes.PathFor(name, TapeFolder.DataExtension);
        file.Writable = true;
        if (mode == 'W') File.WriteAllText(file.Path, "");
    }

    void Close()
    {
        if (!_files.Remove(ByteValue(), out var file)) return;
        if (ReferenceEquals(file, _output)) _output = null;
        if (Accept((byte)',')) { ByteValue(); if (Accept((byte)',')) ByteValue(); }
    }

    DataFile FileFor(int number) => _files.TryGetValue(number, out var f) ? f : throw new BasicException("FILE NOT OPEN");

    DataFile OutputFile(int number) => FileFor(number) is { Writable: true } f ? f : throw new BasicException("NOT OUTPUT FILE");

    DataFile InputFileFor(int number) => FileFor(number) is { Writable: false } f ? f : throw new BasicException("NOT INPUT FILE");

    void PrintFile()
    {
        var file = OutputFile(ByteValue());
        if (!AtEnd) Expect(',');
        Print(file);
        if (ReferenceEquals(file, _output)) _output = null;     // PRINT# ends CMD
    }

    string ReadChar(DataFile file)
    {
        if (file.Device == 0) return Keyboard.TryTake()?.ToString() ?? "";
        if (file.Position >= file.Content!.Length) { _status = 64 | 2; return ""; }
        char c = file.Content[file.Position++];
        _status = file.Position >= file.Content.Length ? 64 : 0;
        return c.ToString();
    }

    void InputFile()
    {
        var file = InputFileFor(ByteValue());
        Expect(',');
        DirectOnly();
        byte[] line = [0];
        int p = 0;
        do
        {
            var v = ParseVariable();
            if (line[p] == ',') p++;
            else (line, p) = (NextRecord(), 0);
            string item = Item(line, ref p);
            if (v.Type == VarType.String) { Set(v, new(item)); continue; }
            double d = ParseNumber(item, out bool ok);
            Set(v, ok ? new(d) : throw new BasicException("BAD DATA"));
        } while (Accept((byte)','));

        byte[] NextRecord()
        {
            if (file.Device == 0) { Screen.BeginInput(); return Bytes(ReadLine(false)); }
            var sb = new StringBuilder();
            for (;;)
            {
                string c = ReadChar(file);
                if (c is "" or "\r") return Bytes(sb.ToString());
                sb.Append(c);
            }
        }
    }
}
