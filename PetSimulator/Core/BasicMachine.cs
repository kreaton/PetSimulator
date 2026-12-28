using System.Diagnostics;
using System.Text;

namespace PetSimulator.Core;

public class BasicException(string message) : Exception(message);

/// <summary>
/// A simulated 32K Commodore PET: the READY prompt, program storage and the main loop. It is an interpreter written
/// from scratch that behaves like Commodore BASIC 2.0; there is no 6502 and no ROM.
/// </summary>
public sealed partial class BasicMachine
{
    const int BasicBytes = 31743;

    /// <summary>The PET's 64K address space. Only the screen, the character set switch and a few system locations mean anything.</summary>
    public byte[] Memory { get; } = new byte[65536];
    public Screen Screen { get; }
    public Keyboard Keyboard { get; } = new();
    public TapeFolder Tapes { get; set; }

    /// <summary>Asks the user for a program file when LOAD (false) or SAVE (true) has no name. Null means cancelled.</summary>
    public Func<bool, string?>? PickFile { get; set; }

    public bool PetSpeed { get; set; }
    public bool Running { get; private set; }
    public bool CursorOn { get; private set; }

    /// <summary>The program has changes that are not in a file.</summary>
    public bool Dirty { get; private set; }
    public string? CurrentFile { get; private set; }

    // Replaced as a whole on every change, so the window can read it while BASIC runs
    volatile ProgramLine[] _program = [];
    public IReadOnlyList<ProgramLine> Program => _program;
    int _programBytes;

    byte[] _code = [0];
    int _pos, _line = -1;       // _line -1 is direct mode
    int _statement;             // where the current statement starts
    bool _jumped;
    int _errorLine = -1;
    (int Line, int Pos)? _cont;

    public BasicMachine(TapeFolder tapes)
    {
        Tapes = tapes;
        Screen = new(Memory);
        PowerOn();
    }

    void PowerOn()
    {
        Array.Clear(Memory);
        Screen.Reset();
        CloseAll();
        SetProgram([]);
        Dirty = false;
        CurrentFile = null;
        ClearVariables();
        _seed = 0x4F1BBCDC;
        _clock.Restart();
        _clockOffset = 0;
        Running = CursorOn = false;
        Screen.Write($"### COMMODORE BASIC ###\r\r {BasicBytes} BYTES FREE\r");
        Ready();
    }

    void Ready() => Screen.Write("\rREADY.\r");

    /// <summary>The machine's main loop; runs until the token is cancelled.</summary>
    public void Run(CancellationToken cancel)
    {
        while (!cancel.IsCancellationRequested)
        {
            try
            {
                Screen.BeginInput();
                Enter(ReadLine(true));
            }
            catch (ResetException) { if (!cancel.IsCancellationRequested) PowerOn(); }
            catch (Exception e) when (!Keyboard.NonInteractive)
            {
                // A bug in the simulator must not take the user's program with it
                Screen.Write("\r?INTERNAL ERROR: " + Petscii.Decode(e.Message, false, true));
                Ready();
            }
        }
        CloseAll();
    }

    string ReadLine(bool atPrompt)
    {
        CursorOn = true;
        try
        {
            for (;;)
            {
                var (key, request) = Keyboard.Wait(atPrompt);
                if (request != null)
                {
                    CursorOn = false;
                    request();
                    CursorOn = true;
                    Screen.BeginInput();
                    continue;
                }
                if (key == Petscii.Return)
                {
                    string line = Screen.ReadLine();
                    Screen.Write(key);
                    return line;
                }
                Screen.Write(key, true);
            }
        }
        finally { CursorOn = false; }
    }

    /// <summary>Handles one line typed at the READY prompt (PETSCII): a program line or a direct command.</summary>
    public void Enter(string line)
    {
        if (string.IsNullOrWhiteSpace(line)) return;
        if (line.TrimStart()[0] is >= '0' and <= '9')
        {
            Guard(() =>
            {
                _line = -1;
                ProgramLine parsed;
                try { parsed = ProgramText.Parse(line) ?? throw new BasicException("SYNTAX"); }
                catch (FormatException) { throw new BasicException("STRING TOO LONG"); }
                Store(parsed);
            }, false);
            return;
        }
        Guard(() =>
        {
            _code = Tok.Tokenize(line);
            _line = -1;
            _pos = 0;
            Execute();
        }, true);
    }

    void Guard(Action action, bool ready)
    {
        Running = ready;                        // storing a line is not running: typing ahead must keep working
        ResyncSpeed();
        try { action(); }
        catch (BasicException e)
        {
            int at = _errorLine >= 0 ? _errorLine : _line >= 0 ? _program[_line].Number : -1;
            _stack.Clear();
            _cont = null;
            _output = null;
            Screen.Write($"\r?{e.Message} ERROR{(at >= 0 ? " IN " + at : "")}");
            ready = true;
        }
        catch (BreakException)
        {
            if (_line >= 0) _cont = (_line, _statement);
            ShowBreak();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
            // The file system refused; say why instead of hiding it behind a BASIC error
            _stack.Clear();
            _cont = null;
            Screen.Write("\r?FILE ERROR: " + Petscii.Decode(e.Message, false, true));
            ready = true;
        }
        finally
        {
            Running = false;
            _errorLine = -1;
            _fnDepth = 0;
        }
        if (ready) Ready();
    }

    void ShowBreak()
    {
        _output = null;
        Screen.Write("\rBREAK" + (_line >= 0 ? " IN " + _program[_line].Number : ""));
    }

    // ----- Program storage -----

    void SetProgram(ProgramLine[] lines)
    {
        _program = lines;
        _programBytes = lines.Sum(l => l.Code.Length + 4);
    }

    void Store(ProgramLine line)
    {
        var lines = _program.ToList();
        int i = IndexOf(line.Number);
        if (i >= 0) lines.RemoveAt(i); else i = ~i;
        if (line.Code.Length > 1) lines.Insert(i, line);
        if (lines.Sum(l => l.Code.Length + 4) > BasicBytes) throw new BasicException("OUT OF MEMORY");
        SetProgram([.. lines]);
        Dirty = lines.Count > 0;
        ClearVariables();
    }

    int IndexOf(int number)
    {
        int lo = 0, hi = _program.Length - 1;
        while (lo <= hi)
        {
            int mid = (lo + hi) / 2, n = _program[mid].Number;
            if (n == number) return mid;
            if (n < number) lo = mid + 1; else hi = mid - 1;
        }
        return ~lo;
    }

    public string GetProgramText() => ProgramText.Save(_program, Screen.LowerCase);

    /// <summary>Writes the program to a text file. Safe to call from another thread.</summary>
    public void SaveTo(string path)
    {
        var program = _program;
        string text = GetProgramText();
        if (Path.GetDirectoryName(path) is { Length: > 0 } dir) Directory.CreateDirectory(dir);
        // Write next to the old file first, so a full disk cannot destroy it
        string temp = path + ".tmp";
        File.WriteAllText(temp, text);
        File.Move(temp, path, true);
        CurrentFile = path;
        if (ReferenceEquals(program, _program)) Dirty = false;
    }

    /// <summary>For the window, through <see cref="Keyboard.Request"/>: replaces the program and shows it as a LOAD.</summary>
    public void LoadFromWindow(string text, string? path)
    {
        var (lines, lower) = ProgramText.Load(text);
        SetLoaded(lines, lower, path);
        ClearVariables();
        string name = path == null ? "" : " " + Petscii.Decode(Path.GetFileNameWithoutExtension(path), false, true);
        Screen.Write($"\rLOADING{name}\r");
        Ready();
    }

    /// <summary>For the window: RUN, whatever is on the line with the cursor.</summary>
    public void RunFromWindow()
    {
        if (Screen.LogicalCol > 0) Screen.Write('\r');
        Screen.Write("RUN\r");
        Enter("RUN");
    }

    public void NewFromWindow()
    {
        NewProgram();
        Screen.Write(Petscii.Clear);
        Ready();
    }

    /// <summary>Adds pasted program lines to the program, or types the text if it is anything else.</summary>
    public void Paste(string text)
    {
        var rows = text.ReplaceLineEndings("\n").Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (rows.Length > 1 && rows.All(r => char.IsAsciiDigit(r[0]) || r[0] is ';' or '#'))
        {
            var (lines, _) = ProgramText.Load(text);
            Guard(() => { foreach (var line in lines) Store(line); Screen.Write($"\r{lines.Length} LINES PASTED"); }, true);
        }
        else Keyboard.Type(Petscii.Decode(text, Screen.LowerCase, true));
    }

    void SetLoaded(ProgramLine[] lines, bool lower, string? path)
    {
        if (lines.Sum(l => l.Code.Length + 4) > BasicBytes) throw new BasicException("OUT OF MEMORY");
        SetProgram(lines);
        Screen.LowerCase = lower;
        CurrentFile = path;
        Dirty = path == null && lines.Length > 0;
    }

    void NewProgram()
    {
        SetProgram([]);
        CurrentFile = null;
        Dirty = false;
        ClearVariables();
    }

    // ----- Main loop -----

    void Execute()
    {
        while (Running)
        {
            _statement = _pos;
            Keyboard.Check();
            byte c = Cur;
            if (c == ':') { _pos++; continue; }
            if (c == 0)
            {
                if (_line < 0) return;
                if (_line + 1 >= _program.Length) return;
                JumpTo(_line + 1);
                _jumped = false;
                continue;
            }
            _jumped = false;
            Statement();
            if (!Running || _jumped) continue;
            c = Cur;
            if (c != 0 && c != ':') throw Syntax();
        }
    }

    /// <summary>Continue at a program line; past the last one the program ends.</summary>
    void JumpTo(int index)
    {
        _jumped = true;
        if (index >= _program.Length) { Running = false; return; }
        _line = index;
        _code = _program[index].Code;
        _pos = 0;
    }

    static BasicException Syntax() => new("SYNTAX");
    static BasicException Illegal() => new("ILLEGAL QUANTITY");
    static BasicException Mismatch() => new("TYPE MISMATCH");

    /// <summary>The next byte that is not a space.</summary>
    byte Cur
    {
        get
        {
            while (_code[_pos] == ' ') _pos++;
            return _code[_pos];
        }
    }

    bool Accept(byte token)
    {
        if (Cur != token) return false;
        _pos++;
        return true;
    }

    void Expect(int token)
    {
        if (Cur != token) throw Syntax();
        _pos++;
    }

    bool AtEnd => Cur is 0 or (byte)':';

    void SkipStatement()
    {
        bool quote = false;
        for (; _code[_pos] != 0; _pos++)
        {
            if (_code[_pos] == '"') quote = !quote;
            else if (_code[_pos] == ':' && !quote) return;
        }
    }

    void SkipLine()
    {
        while (_code[_pos] != 0) _pos++;
    }

    // ----- Speed: every operation is charged roughly what it cost on a 1 MHz PET -----

    readonly Stopwatch _speedClock = Stopwatch.StartNew();
    double _owed;               // simulated microseconds since the last resync

    void ResyncSpeed()
    {
        _speedClock.Restart();
        _owed = 0;
    }

    void Tick(double microseconds)
    {
        if (!PetSpeed) return;
        _owed += microseconds;
        double real = _speedClock.Elapsed.TotalMicroseconds;
        if (_owed - real > 4000) Thread.Sleep((int)((_owed - real) / 1000));
        else if (real - _owed > 100_000) ResyncSpeed();
    }

    // ----- Clock: TI counts jiffies, 60 per second -----

    const int DayJiffies = 5184000;
    readonly Stopwatch _clock = Stopwatch.StartNew();
    int _clockOffset;

    int Jiffies
    {
        get => (int)(((long)(_clock.Elapsed.TotalSeconds * 60) + _clockOffset) % DayJiffies);
        set { _clock.Restart(); _clockOffset = value; }
    }

    // ----- Memory -----

    int Peek(int address)
    {
        switch (address)
        {
            case 141: return Jiffies >> 16;
            case 142: return Jiffies >> 8 & 255;
            case 143: return Jiffies & 255;
            case 151: return Keyboard.HeldKey;
            case 152: return Keyboard.ShiftHeld ? 1 : 0;
            case 158: return Math.Min(Keyboard.Count, 255);
            case 159: return Screen.Reverse ? 1 : 0;
            case 198: return Screen.LogicalCol;
            case 216: return Screen.Row;
            case 50000: return 1;               // what programs check to recognise BASIC 2.0
            default: return Memory[address];
        }
    }

    void Poke(int address, int value)
    {
        switch (address)
        {
            case 158: Keyboard.Truncate(value); break;
            case 159: Screen.Reverse = value != 0; break;
            case 198: Screen.Col = value % Screen.Cols; break;
            case 216: Screen.Row = Math.Min(value, Screen.Rows - 1); break;
            case < 0x9000 or (>= 0xE800 and < 0xF000): Memory[address] = (byte)value; break;
        }                                       // the rest is ROM
    }

    int FreeBytes => BasicBytes - _programBytes - _scalars.Count * 7 - _arrayBytes - _stringBytes;
}
