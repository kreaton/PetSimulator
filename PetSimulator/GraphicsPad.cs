using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using PetSimulator.Core;

namespace PetSimulator;

/// <summary>The PET's graphics characters to click on. The small letter is the key that gives the same character with Shift.</summary>
public sealed class GraphicsPad : Control
{
    const int Columns = 16, CellW = 40, CellH = 38, Pixel = 2;
    static readonly char[] Codes = [.. Enumerable.Range(0xC0, 32).Concat(Enumerable.Range(0xA0, 32)).Select(c => c == 0xDE ? Petscii.Pi : (char)c)];

    readonly BasicMachine _pet;
    readonly Action<char> _press;

    public GraphicsPad(BasicMachine pet, Action<char> press)
    {
        (_pet, _press) = (pet, press);
        Width = Columns * CellW;
        Height = Codes.Length / Columns * CellH;
        Cursor = new Cursor(StandardCursorType.Hand);
    }

    public override void Render(DrawingContext dc)
    {
        dc.FillRectangle(Brushes.Transparent, new Rect(Bounds.Size));
        var key = new SolidColorBrush(Color.FromRgb(0x3A, 0x3D, 0x40));
        for (int i = 0; i < Codes.Length; i++)
        {
            double x = i % Columns * CellW, y = i / Columns * CellH;
            dc.DrawRectangle(key, null, new Rect(x + 1, y + 1, CellW - 2, CellH - 2), 3, 3);
            byte code = Petscii.ToScreen(Codes[i]);
            for (int row = 0; row < 8; row++)
            {
                int bits = PetFont.Row(code, row, _pet.Screen.LowerCase);
                for (int col = 0; col < 8; col++)
                    if ((bits & 0x80 >> col) != 0) dc.FillRectangle(Brushes.White, new Rect(x + 6 + col * Pixel, y + 11 + row * Pixel, Pixel, Pixel));
            }
            if (Codes[i] is > '\u00C0' and < '\u00DB')
                dc.DrawText(new FormattedText(((char)(Codes[i] - 0x80)).ToString(), System.Globalization.CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
                    Typeface.Default, 11, Brushes.Silver), new Point(x + 27, y + 3));
        }
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        var p = e.GetPosition(this);
        int i = (int)(p.Y / CellH) * Columns + (int)(p.X / CellW);
        if (i >= 0 && i < Codes.Length) _press(Codes[i]);
        e.Handled = true;                       // keeps the focus on the PET's screen
    }
}
