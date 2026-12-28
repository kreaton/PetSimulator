using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Threading;
using PetSimulator.Core;
using Screen = PetSimulator.Core.Screen;

namespace PetSimulator;

/// <summary>Shows the PET's screen memory and turns key presses into PET keys.</summary>
public sealed class ScreenView : Control
{
    const int W = Screen.Cols * 8, H = Screen.Rows * 8, Border = 8;

    readonly BasicMachine _pet;
    readonly WriteableBitmap _bitmap = new(new PixelSize(W, H), new Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Opaque);
    readonly byte[] _shown = new byte[Screen.Cols * Screen.Rows], _now = new byte[Screen.Cols * Screen.Rows];
    readonly int[] _pixels = new int[W * H];
    int _state = -1, _ink;
    bool _shift;
    DateTime _blinkStart = DateTime.UtcNow;

    public ScreenView(BasicMachine pet)
    {
        _pet = pet;
        Focusable = true;
        RenderOptions.SetBitmapInterpolationMode(this, BitmapInterpolationMode.None);
        var timer = new DispatcherTimer(TimeSpan.FromMilliseconds(16), DispatcherPriority.Render, (_, _) => Update());
        AttachedToVisualTree += (_, _) => timer.Start();
        DetachedFromVisualTree += (_, _) => timer.Stop();
    }

    public Color Phosphor
    {
        set { _ink = unchecked((int)value.ToUInt32()); _state = -1; }
    }

    /// <summary>Redraws the picture if anything changed.</summary>
    public void Update()
    {
        bool blink = (int)((DateTime.UtcNow - _blinkStart).TotalMilliseconds / 333) % 2 == 0;
        int cursor = _pet.CursorOn && blink ? _pet.Screen.Row * Screen.Cols + _pet.Screen.Col : -1;
        bool lower = _pet.Screen.LowerCase;
        int state = (cursor + 1) * 2 + (lower ? 1 : 0);
        _pet.Memory.AsSpan(Screen.Base, _now.Length).CopyTo(_now);
        if (state == _state && _now.AsSpan().SequenceEqual(_shown)) return;
        _state = state;
        _now.CopyTo(_shown, 0);

        const int paper = unchecked((int)0xFF080C09);
        for (int i = 0; i < _now.Length; i++)
        {
            byte code = i == cursor ? (byte)(_now[i] ^ 0x80) : _now[i];
            int at = i / Screen.Cols * 8 * W + i % Screen.Cols * 8;
            for (int y = 0; y < 8; y++, at += W)
            {
                int bits = PetFont.Row(code, y, lower);
                for (int x = 0; x < 8; x++) _pixels[at + x] = (bits & 0x80 >> x) != 0 ? _ink : paper;
            }
        }
        using (var frame = _bitmap.Lock())
            for (int y = 0; y < H; y++) Marshal.Copy(_pixels, y * W, frame.Address + y * frame.RowBytes, W);
        InvalidateVisual();
    }

    public override void Render(DrawingContext dc)
    {
        dc.FillRectangle(new SolidColorBrush(Color.FromUInt32(0xFF080C09)), new Rect(Bounds.Size));
        // Whole device pixels per PET pixel keep the characters sharp on any display scaling
        double dpi = TopLevel.GetTopLevel(this)?.RenderScaling ?? 1;
        double fit = Math.Min(Bounds.Width * dpi / (W + Border * 2), Bounds.Height * dpi / (H + Border * 2));
        double scale = (fit >= 1 ? Math.Floor(fit) : fit) / dpi;
        double w = W * scale, h = H * scale;
        double x = Math.Round((Bounds.Width - w) / 2 * dpi) / dpi, y = Math.Round((Bounds.Height - h) / 2 * dpi) / dpi;
        dc.DrawImage(_bitmap, new Rect(0, 0, W, H), new Rect(x, y, w, h));
    }

    // ----- Keys -----

    /// <summary>Sends a key to the PET, as if it was pressed.</summary>
    public void Press(char petscii)
    {
        _blinkStart = DateTime.UtcNow;
        // Like the PET, a running program only gets ten keys ahead
        if (_pet.Running && _pet.Keyboard.Count >= 10) return;
        _pet.Keyboard.Type(petscii.ToString());
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        Focus();
    }

    protected override void OnTextInput(TextInputEventArgs e)
    {
        base.OnTextInput(e);
        foreach (char typed in e.Text ?? "")
        {
            if (char.IsControl(typed) || typed is '{' or '}') continue;
            if (char.IsAsciiLetter(typed))
            {
                // Go by the shift key, so that Caps Lock does not type graphics
                char letter = char.ToUpperInvariant(typed);
                _pet.Keyboard.HeldKey = (byte)letter;
                Press(_shift ? (char)(letter + 0x80) : letter);
                continue;
            }
            try
            {
                string s = Petscii.Decode(typed.ToString(), false);
                _pet.Keyboard.HeldKey = (byte)s[0];
                Press(s[0]);
            }
            catch (FormatException) { }         // no such character on a PET
        }
        e.Handled = true;
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        _shift = e.KeyModifiers.HasFlag(KeyModifiers.Shift) || e.Key is Key.LeftShift or Key.RightShift;
        _pet.Keyboard.ShiftHeld = _shift;
        if (e.Key == Key.Tab) { e.Handled = true; return; }     // would leave the screen
        if (e.Key == Key.R && e.KeyModifiers is KeyModifiers.Control or (KeyModifiers.Control | KeyModifiers.Shift))
        {
            Press(_shift ? Petscii.ReverseOff : Petscii.ReverseOn);
            e.Handled = true;
            return;
        }
        if (e.KeyModifiers is not (KeyModifiers.None or KeyModifiers.Shift)) return;
        if (e.Key == Key.Escape) { _pet.Keyboard.Stop(); e.Handled = true; return; }
        char key = e.Key switch
        {
            Key.Enter => _shift ? Petscii.ShiftReturn : Petscii.Return,
            Key.Back => _shift ? Petscii.Insert : Petscii.Delete,
            Key.Delete => Petscii.Delete,
            Key.Insert => Petscii.Insert,
            Key.Left => Petscii.Left,
            Key.Right => Petscii.Right,
            Key.Up => Petscii.Up,
            Key.Down => Petscii.Down,
            Key.Home => _shift ? Petscii.Clear : Petscii.Home,
            _ => '\0',
        };
        if (key == '\0') return;
        _pet.Keyboard.HeldKey = (byte)key;
        Press(key);
        e.Handled = true;
    }

    protected override void OnKeyUp(KeyEventArgs e)
    {
        base.OnKeyUp(e);
        if (e.Key is Key.LeftShift or Key.RightShift) _pet.Keyboard.ShiftHeld = _shift = false;
        else _pet.Keyboard.HeldKey = 255;
    }

    protected override void OnLostFocus(FocusChangedEventArgs e)
    {
        base.OnLostFocus(e);
        _pet.Keyboard.HeldKey = 255;
        _pet.Keyboard.ShiftHeld = _shift = false;
    }
}
