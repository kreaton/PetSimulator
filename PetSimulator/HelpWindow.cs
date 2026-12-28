using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Platform;

namespace PetSimulator;

/// <summary>Shows HOWTO.md, with a small Markdown reader for what the guide uses: headings, text, lists, tables and code.</summary>
public sealed class HelpWindow : Window
{
    static readonly FontFamily Mono = new("Cascadia Mono,Consolas,Menlo,DejaVu Sans Mono,Liberation Mono,monospace");
    static readonly IBrush CodeBrush = new SolidColorBrush(Color.FromRgb(0x8C, 0xF0, 0xA0)), CodeBack = new SolidColorBrush(Color.FromRgb(0x10, 0x16, 0x12)),
        Line = new SolidColorBrush(Color.FromRgb(0x48, 0x4C, 0x50));

    public HelpWindow()
    {
        Title = "How to use PET BASIC";
        Width = 980;
        Height = 760;
        var page = new StackPanel { Margin = new Thickness(28, 16, 28, 40), Spacing = 10, MaxWidth = 760 };
        var topics = new ListBox { Width = 250, Background = Brushes.Transparent };
        using (var reader = new StreamReader(AssetLoader.Open(new Uri("avares://PetSimulator/Assets/HOWTO.md")))) Build(reader.ReadToEnd(), page, topics);
        var scroll = new ScrollViewer { Content = page };
        topics.SelectionChanged += (_, _) =>
        {
            if (topics.SelectedItem is ListBoxItem { Tag: Control target } && target.TranslatePoint(default, page) is { } p) scroll.Offset = new Vector(0, p.Y);
        };
        DockPanel.SetDock(topics, Dock.Left);
        Content = new DockPanel { Children = { topics, scroll } };
        KeyDown += (_, e) => { if (e.Key == Key.Escape) Close(); };
    }

    static void Build(string text, StackPanel page, ListBox topics)
    {
        var lines = text.ReplaceLineEndings("\n").Split('\n');
        for (int i = 0; i < lines.Length;)
        {
            string l = lines[i];
            if (l.Trim().Length == 0) { i++; continue; }
            if (l.StartsWith("```"))
            {
                int end = i + 1;
                while (end < lines.Length && !lines[end].StartsWith("```")) end++;
                page.Children.Add(new Border
                {
                    Background = CodeBack, CornerRadius = new CornerRadius(4), Padding = new Thickness(12, 8),
                    Child = new SelectableTextBlock { Text = string.Join("\n", lines[(i + 1)..end]), FontFamily = Mono, Foreground = CodeBrush, FontSize = 13 },
                });
                i = end + 1;
            }
            else if (l[0] == '#')
            {
                int level = l.TakeWhile(c => c == '#').Count();
                string title = l[level..].Trim();
                var heading = Text(title, level == 1 ? 28 : level == 2 ? 21 : 16);
                heading.FontWeight = FontWeight.SemiBold;
                heading.Margin = new Thickness(0, level == 1 ? 0 : 14, 0, 0);
                page.Children.Add(heading);
                if (level == 2) topics.Items.Add(new ListBoxItem { Content = title, Tag = heading, Padding = new Thickness(12, 6) });
                i++;
            }
            else if (l[0] == '|')
            {
                int end = i;
                while (end < lines.Length && lines[end].StartsWith('|')) end++;
                page.Children.Add(Table(lines[i..end]));
                i = end;
            }
            else if (l.StartsWith("- "))
            {
                string item = l[2..];
                for (i++; i < lines.Length && lines[i].StartsWith("  "); i++) item += " " + lines[i].Trim();
                var row = new DockPanel { Margin = new Thickness(8, 0, 0, 0) };
                var dot = new TextBlock { Text = "•", Width = 16 };
                DockPanel.SetDock(dot, Dock.Left);
                row.Children.Add(dot);
                row.Children.Add(Text(item));
                page.Children.Add(row);
            }
            else
            {
                string paragraph = l;
                for (i++; i < lines.Length && lines[i].Length > 0 && !lines[i].StartsWith("- ") && lines[i][0] is not ('#' or '|' or '`' ); i++) paragraph += " " + lines[i];
                page.Children.Add(Text(paragraph));
            }
        }
    }

    static Grid Table(string[] lines)
    {
        // A \| inside a cell would need more; the guide does not use it
        var rows = lines.Where((_, n) => n != 1).Select(l => l.Trim().Trim('|').Split('|').Select(c => c.Trim()).ToArray()).ToArray();
        var grid = new Grid();
        int columns = rows[0].Length;
        for (int c = 0; c < columns; c++) grid.ColumnDefinitions.Add(new ColumnDefinition(c == columns - 1 ? new GridLength(1, GridUnitType.Star) : GridLength.Auto));
        for (int r = 0; r < rows.Length; r++)
        {
            grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            for (int c = 0; c < columns && c < rows[r].Length; c++)
            {
                var text = Text(rows[r][c]);
                text.MaxWidth = c == columns - 1 ? double.PositiveInfinity : 330;
                if (r == 0) text.FontWeight = FontWeight.SemiBold;
                var cell = new Border { BorderBrush = Line, BorderThickness = new Thickness(0, 0, 0, 1), Padding = new Thickness(0, 5, 18, 5), Child = text };
                Grid.SetRow(cell, r);
                Grid.SetColumn(cell, c);
                grid.Children.Add(cell);
            }
        }
        return grid;
    }

    /// <summary>Text with `code` and **bold** parts.</summary>
    static SelectableTextBlock Text(string s, double size = 14)
    {
        var block = new SelectableTextBlock { TextWrapping = TextWrapping.Wrap, FontSize = size, Inlines = [] };
        var code = s.Split('`');
        for (int i = 0; i < code.Length; i++)
        {
            if (i % 2 == 1) { block.Inlines!.Add(new Run(code[i]) { FontFamily = Mono, Foreground = CodeBrush }); continue; }
            var bold = code[i].Split("**");
            for (int j = 0; j < bold.Length; j++)
            {
                if (bold[j].Length == 0) continue;
                var run = new Run(bold[j]);
                if (j % 2 == 1) run.FontWeight = FontWeight.Bold;
                block.Inlines!.Add(run);
            }
        }
        return block;
    }
}
