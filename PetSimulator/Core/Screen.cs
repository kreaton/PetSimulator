using System.Text;

namespace PetSimulator.Core;

/// <summary>The 40x25 screen at address 32768 with the PET's full-screen editor: linked lines, quote mode and insert mode.</summary>
public sealed class Screen(byte[] memory)
{
    public const int Cols = 40, Rows = 25, Base = 0x8000, CharsetAddress = 59468;

    readonly bool[] _continued = new bool[Rows];    // row is the second half of an 80 character line
    int _inserts, _inputRow, _inputCol;
    bool _quote;

    public int Row { get; set; }
    public int Col { get; set; }
    public bool Reverse { get; set; }
    public bool LowerCase
    {
        get => (memory[CharsetAddress] & 2) != 0;
        set => memory[CharsetAddress] = (byte)(value ? 14 : 12);
    }

    /// <summary>Column within the 80 character line, as POS sees it.</summary>
    public int LogicalCol => Col + (_continued[Row] ? Cols : 0);

    public void Reset()
    {
        LowerCase = false;
        Clear();
        EndLineModes();
    }

    void EndLineModes()
    {
        _quote = Reverse = false;
        _inserts = 0;
    }

    /// <summary>Called before the screen is cleared.</summary>
    public Action? Clearing { get; set; }

    public void Clear()
    {
        Clearing?.Invoke();
        memory.AsSpan(Base, Cols * Rows).Fill(32);
        Array.Clear(_continued);
        Row = Col = 0;
    }

    public void Write(string s)
    {
        foreach (char c in s) Write(c);
    }

    /// <param name="typing">The character comes from the keyboard, not from PRINT or LIST.</param>
    public void Write(char c, bool typing = false)
    {
        if (c is Petscii.Return or Petscii.ShiftReturn) { NewLine(); return; }

        if (Petscii.IsControl(c))
        {
            // In quote or insert mode a control key is shown as a reversed character and becomes part of the text
            bool acts = typing && (c == Petscii.Insert || (c == Petscii.Delete && _inserts == 0));
            if ((_quote || _inserts > 0) && !acts) { Put(Petscii.ToScreen(c), typing); return; }
            switch (c)
            {
                case Petscii.Down: MoveDown(); break;
                case Petscii.Up: if (Row > 0) Row--; break;
                case Petscii.Right: if (Col < Cols - 1) Col++; else { MoveDown(); Col = 0; } break;
                case Petscii.Left: if (Col > 0) Col--; else if (Row > 0) { Row--; Col = Cols - 1; } break;
                case Petscii.Home: Row = Col = 0; break;
                case Petscii.Clear: Clear(); break;
                case Petscii.ReverseOn: Reverse = true; break;
                case Petscii.ReverseOff: Reverse = false; break;
                case Petscii.Delete: DeleteChar(); break;
                case Petscii.Insert: InsertChar(); break;
                case (char)14: LowerCase = true; break;
                case (char)142: LowerCase = false; break;
            }
            return;
        }
        if (c == '"') _quote = !_quote;
        Put((byte)(Petscii.ToScreen(c) | (Reverse ? 0x80 : 0)), typing);
    }

    void Put(byte code, bool typing)
    {
        memory[Base + Row * Cols + Col] = code;
        if (_inserts > 0) _inserts--;
        if (Col < Cols - 1) { Col++; return; }

        bool second = _continued[Row];
        bool atBottom = Row == Rows - 1;
        MoveDown();
        Col = 0;
        if (second) { _continued[Row] = false; return; }
        if (_continued[Row]) return;
        // Someone editing a listing must not run into the line below
        if (typing && !atBottom) InsertRow(Row);
        _continued[Row] = true;
        if (Row < Rows - 1) _continued[Row + 1] = false;
    }

    void MoveDown()
    {
        if (Row < Rows - 1) Row++;
        else ScrollUp();
    }

    void NewLine()
    {
        if (Row < Rows - 1 && _continued[Row + 1]) Row++;
        MoveDown();
        Col = 0;
        EndLineModes();
    }

    void ScrollUp()
    {
        Array.Copy(memory, Base + Cols, memory, Base, Cols * (Rows - 1));
        memory.AsSpan(Base + Cols * (Rows - 1), Cols).Fill(32);
        Array.Copy(_continued, 1, _continued, 0, Rows - 1);
        _continued[Rows - 1] = _continued[0] = false;
        _inputRow--;
    }

    void InsertRow(int row)
    {
        Array.Copy(memory, Base + row * Cols, memory, Base + (row + 1) * Cols, Cols * (Rows - 1 - row));
        memory.AsSpan(Base + row * Cols, Cols).Fill(32);
        Array.Copy(_continued, row, _continued, row + 1, Rows - 1 - row);
        _continued[row] = false;
    }

    int LineStart(int row) => (_continued[row] ? row - 1 : row) * Cols;
    int LineEnd(int row) => (row < Rows - 1 && _continued[row + 1] ? row + 2 : row + 1) * Cols - 1;

    void DeleteChar()
    {
        if (Col > 0) Col--;
        else if (Row > 0) { Row--; Col = Cols - 1; }
        else return;
        int at = Row * Cols + Col, end = LineEnd(Row);
        Array.Copy(memory, Base + at + 1, memory, Base + at, end - at);
        memory[Base + end] = 32;
    }

    void InsertChar()
    {
        int end = LineEnd(Row);
        if (memory[Base + end] != 32)
        {
            if (end - LineStart(Row) >= Cols) return;   // 80 characters is the limit
            if (Row == Rows - 1) { ScrollUp(); Row--; }
            else InsertRow(Row + 1);
            _continued[Row + 1] = true;
            end = LineEnd(Row);
        }
        int at = Row * Cols + Col;
        Array.Copy(memory, Base + at, memory, Base + at + 1, end - at);
        memory[Base + at] = 32;
        _inserts++;
    }

    /// <summary>Remembers where input starts, so a prompt before it is not read back.</summary>
    public void BeginInput() => (_inputRow, _inputCol) = (Row, Col);

    /// <summary>Reads the 80 character line the cursor is on, as the PET does when RETURN is pressed.</summary>
    public string ReadLine()
    {
        int start = LineStart(Row), end = LineEnd(Row);
        int input = _inputRow * Cols + _inputCol;
        if (_inputRow >= 0 && input >= start && input <= end) start = input;
        while (end >= start && memory[Base + end] == 32) end--;
        var sb = new StringBuilder();
        bool quote = false;
        for (int i = start; i <= end; i++)
        {
            char c = Petscii.FromScreen(memory[Base + i], quote);
            if (c == '"') quote = !quote;
            sb.Append(c);
        }
        return sb.ToString();
    }

    /// <summary>The screen as readable text, for copying.</summary>
    public string GetText()
    {
        var sb = new StringBuilder();
        for (int r = 0; r < Rows; r++)
        {
            var line = new StringBuilder();
            for (int c = 0; c < Cols; c++) line.Append(Petscii.FromScreen((byte)(memory[Base + r * Cols + c] & 0x7F), false));
            sb.Append(Petscii.Encode(line.ToString(), LowerCase).Replace("{$A0}", " ").TrimEnd()).Append('\n');
        }
        return sb.ToString().TrimEnd('\n');
    }
}
