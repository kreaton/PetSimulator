using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using PetSimulator.Core;

namespace PetSimulator;

public sealed class MainWindow : Window
{
    static readonly KeyModifiers Command = OperatingSystem.IsMacOS() ? KeyModifiers.Meta : KeyModifiers.Control;
    static readonly FilePickerFileType BasicFiles = new("BASIC program (text)") { Patterns = ["*.bas", "*.txt"], AppleUniformTypeIdentifiers = ["public.plain-text"], MimeTypes = ["text/plain"] };
    static readonly FilePickerFileType AllFiles = new("All files") { Patterns = ["*"] };

    readonly Settings _settings;
    readonly CancellationTokenSource _cancel = new();
    readonly ScreenView _screen;
    readonly GraphicsPad _pad;
    readonly Border _padPanel;
    readonly Menu _menu;
    readonly TextBlock _fileText = new(), _stateText = new();
    readonly Border _status;
    readonly List<Action> _checks = [];
    readonly List<(KeyGesture Gesture, Action Action)> _shortcuts = [];
    const double PadHeight = 164;
    bool _closeAnyway, _padLower;
    HelpWindow? _help;

    public BasicMachine Pet { get; }

    public MainWindow(Settings settings, string? file = null)
    {
        _settings = settings;
        Pet = new(new TapeFolder(settings.TapeFolder)) { PetSpeed = settings.PetSpeed };
        Pet.PickFile = save => Dispatcher.UIThread.InvokeAsync(() => save ? PickSave() : PickOpen()).GetAwaiter().GetResult();

        Width = 1040;
        Height = 770 + (settings.Graphics ? PadHeight : 0);        // room for three times the PET's pixels
        MinWidth = 480;
        MinHeight = 360;
        Background = new SolidColorBrush(Color.FromRgb(0x20, 0x22, 0x24));
        Icon = new WindowIcon(AssetLoader.Open(new Uri("avares://PetSimulator/Assets/app.ico")));

        _screen = new(Pet);
        _pad = new(Pet, c => { _screen.Press(c); _screen.Focus(); });
        _menu = BuildMenu();
        _padPanel = BuildPadPanel();
        _status = new Border
        {
            Padding = new Thickness(12, 4),
            Child = new Grid { ColumnDefinitions = new("*,Auto"), Children = { _fileText, _stateText } },
        };
        Grid.SetColumn(_stateText, 1);
        _fileText.TextTrimming = TextTrimming.CharacterEllipsis;
        _fileText.FontSize = _stateText.FontSize = 12;

        DockPanel.SetDock(_menu, Dock.Top);
        DockPanel.SetDock(_status, Dock.Bottom);
        DockPanel.SetDock(_padPanel, Dock.Bottom);
        Content = new DockPanel { Children = { _menu, _status, _padPanel, new Border { Padding = new Thickness(10, 4), Child = _screen } } };

        ApplySettings();
        var timer = new DispatcherTimer(TimeSpan.FromMilliseconds(200), DispatcherPriority.Background, (_, _) => ShowState());
        Opened += (_, _) =>
        {
            timer.Start();
            FitOnDisplay();
            _screen.Focus();
            ShowState();
            // Interpreted programs may nest deeply in brackets, so give the thread some room
            new Thread(() => Pet.Run(_cancel.Token), 4 * 1024 * 1024) { IsBackground = true, Name = "BASIC" }.Start();
            if (file != null) OpenPath(file);
        };
        Closed += (_, _) =>
        {
            timer.Stop();
            _cancel.Cancel();
            Pet.Keyboard.Reset();
        };
    }

    // ----- Building the window -----

    Menu BuildMenu()
    {
        var samples = Item("_Samples", null);
        string folder = Path.Combine(AppContext.BaseDirectory, "samples");
        if (Directory.Exists(folder))
            foreach (string path in Directory.EnumerateFiles(folder, "*.bas").Order())
                samples.Items.Add(Item(Path.GetFileNameWithoutExtension(path), () => Do(async () => { if (await MayDiscard()) OpenPath(path); })));

        return new Menu
        {
            Items =
            {
                Group("_File",
                    Item("_New program", () => Do(async () => { if (await MayDiscard()) AtPrompt(Pet.NewFromWindow); }), Key.N, Command),
                    Item("_Open text file…", () => Do(async () => { if (await MayDiscard() && await PickOpen() is { } path) OpenPath(path); }), Key.O, Command),
                    samples,
                    new Separator(),
                    Item("_Save as text", () => Do(() => Save(false)), Key.S, Command),
                    Item("Save _as…", () => Do(() => Save(true)), Key.S, Command | KeyModifiers.Shift),
                    new Separator(),
                    Item("Show _tape folder", () => Do(ShowTapeFolder)),
                    Item("_Choose tape folder…", () => Do(ChooseTapeFolder)),
                    new Separator(),
                    Item("E_xit", Close)),
                Group("_Edit",
                    Item("_Copy screen", () => Do(() => Copy(Pet.Screen.GetText())), Key.C, Command),
                    Item("Copy program _listing", () => Do(() => Copy(Pet.GetProgramText()))),
                    Item("_Paste", () => Do(Paste), Key.V, Command)),
                Group("_Machine",
                    Item("_Run", () => { if (!Pet.Running) Pet.Keyboard.Request(Pet.RunFromWindow); }, Key.F5),
                    Item("_Stop (Esc)", Pet.Keyboard.Stop),
                    Item("Switch off and on again", () => Do(async () => { if (await MayDiscard()) Pet.Keyboard.Reset(); })),
                    new Separator(),
                    Check("_PET speed", () => _settings.PetSpeed, () => _settings.PetSpeed = true),
                    Check("_Full speed", () => !_settings.PetSpeed, () => _settings.PetSpeed = false)),
                Group("_View",
                    Check("_Green screen", () => _settings.Color == "Green", () => _settings.Color = "Green"),
                    Check("_White screen", () => _settings.Color == "White", () => _settings.Color = "White"),
                    Check("_Amber screen", () => _settings.Color == "Amber", () => _settings.Color = "Amber"),
                    new Separator(),
                    Check("G_raphics keys", () => _settings.Graphics, ToggleGraphics, Key.F2),
                    Item("_Upper/lower case letters", () => Pet.Screen.LowerCase = !Pet.Screen.LowerCase, Key.F3),
                    Item("Full s_creen", ToggleFullScreen, Key.F11)),
                Group("_Help",
                    Item("_How-to guide", ShowHelp, Key.F1),
                    Item("_About", ShowAbout)),
            },
        };
    }

    static MenuItem Group(string header, params Control[] items)
    {
        var m = new MenuItem { Header = header };
        foreach (var i in items) m.Items.Add(i);
        return m;
    }

    MenuItem Item(string header, Action? action, Key key = Key.None, KeyModifiers modifiers = KeyModifiers.None)
    {
        var m = new MenuItem { Header = header };
        if (action == null) return m;
        m.Click += (_, _) => { action(); _screen.Focus(); };
        if (key != Key.None)
        {
            m.InputGesture = new KeyGesture(key, modifiers);
            _shortcuts.Add((m.InputGesture, action));
        }
        return m;
    }

    MenuItem Check(string header, Func<bool> isOn, Action set, Key key = Key.None)
    {
        var m = Item(header, () => { set(); ApplySettings(); _settings.Save(); }, key);
        m.ToggleType = MenuItemToggleType.CheckBox;
        _checks.Add(() => m.IsChecked = isOn());
        return m;
    }

    Border BuildPadPanel()
    {
        var keys = new StackPanel { Orientation = Orientation.Vertical, Spacing = 3, Margin = new Thickness(12, 0, 0, 0) };
        foreach (var (text, code) in new[] { ("CLR", Petscii.Clear), ("HOME", Petscii.Home), ("RVS ON", Petscii.ReverseOn), ("RVS OFF", Petscii.ReverseOff) })
        {
            var b = new Button { Content = text, Focusable = false, Width = 84, FontSize = 12, Padding = new Thickness(4, 6), HorizontalContentAlignment = HorizontalAlignment.Center };
            b.Click += (_, _) => { _screen.Press(code); _screen.Focus(); };
            keys.Children.Add(b);
        }
        return new Border
        {
            Padding = new Thickness(10, 4),
            Child = new Viewbox
            {
                StretchDirection = StretchDirection.DownOnly,
                Child = new StackPanel { Orientation = Orientation.Horizontal, Children = { _pad, keys } },
            },
        };
    }

    void ApplySettings()
    {
        Pet.PetSpeed = _settings.PetSpeed;
        _screen.Phosphor = _settings.Color switch { "White" => Color.FromRgb(0xE4, 0xF0, 0xFF), "Amber" => Color.FromRgb(0xFF, 0xB0, 0x30), _ => Color.FromRgb(0x5C, 0xFF, 0x7A) };
        _padPanel.IsVisible = _settings.Graphics && WindowState != WindowState.FullScreen;
        foreach (var c in _checks) c();
    }

    void ShowState()
    {
        string name = Pet.CurrentFile is { } f ? Path.GetFileName(f) : Pet.Program.Count > 0 ? "Unsaved program" : "No program";
        Title = (Pet.Dirty ? "● " : "") + name + " – PET Simulator";
        _fileText.Text = Pet.CurrentFile ?? name;
        _stateText.Text = (Pet.Running ? "Running, Esc stops" : "Ready") + (_settings.PetSpeed ? "  ·  PET speed" : "  ·  Full speed") + "  ·  F1 guide";
        if (_padLower != Pet.Screen.LowerCase) { _padLower = !_padLower; _pad.InvalidateVisual(); }
    }

    /// <summary>The window grows for the graphics keys, so that the screen keeps its size.</summary>
    void ToggleGraphics()
    {
        _settings.Graphics = !_settings.Graphics;
        if (WindowState == WindowState.Normal) Height = Math.Max(MinHeight, Height + (_settings.Graphics ? PadHeight : -PadHeight));
    }

    void FitOnDisplay()
    {
        if (Screens.ScreenFromWindow(this) is not { } display) return;
        double w = display.WorkingArea.Width / display.Scaling, h = display.WorkingArea.Height / display.Scaling - 40;     // 40 for the title bar
        if (Width <= w && Height <= h) return;
        Width = Math.Min(Width, w);
        Height = Math.Min(Height, h);
        Position = new PixelPoint(display.WorkingArea.X + (int)((w - Width) / 2 * display.Scaling), display.WorkingArea.Y);
    }

    void ToggleFullScreen()
    {
        bool full = WindowState != WindowState.FullScreen;
        WindowState = full ? WindowState.FullScreen : WindowState.Normal;
        _menu.IsVisible = _status.IsVisible = !full;
        ApplySettings();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled) return;
        foreach (var (gesture, action) in _shortcuts)
        {
            if (e.Key != gesture.Key || e.KeyModifiers != gesture.KeyModifiers) continue;
            e.Handled = true;
            action();
            return;
        }
    }

    // ----- Commands -----

    /// <summary>Runs a command and shows what went wrong instead of ending the program.</summary>
    async void Do(Func<Task> command)
    {
        try { await command(); }
        catch (Exception e) { await Ask(e.Message, "OK"); }
        _screen.Focus();
    }

    /// <summary>Stops a running program and then does something at the READY prompt.</summary>
    void AtPrompt(Action action)
    {
        Pet.Keyboard.Request(() =>
        {
            try { action(); }
            catch (Exception e) when (e is FormatException or BasicException) { Dispatcher.UIThread.Post(() => Do(() => Ask(e.Message, "OK"))); }
        });
        if (Pet.Running) Pet.Keyboard.Stop();
    }

    void OpenPath(string path) => Do(async () =>
    {
        // Far more than 31743 bytes of program can be; keeps someone from opening a film
        if (new FileInfo(path).Length > 2_000_000) throw new IOException("This file is too large to be a BASIC program.");
        string text = await File.ReadAllTextAsync(path);
        ProgramText.Load(text);                 // complain before the current program is gone
        AtPrompt(() => Pet.LoadFromWindow(text, path));
    });

    async Task Save(bool ask)
    {
        string? path = ask || Pet.CurrentFile == null || IsSample(Pet.CurrentFile) ? await PickSave() : Pet.CurrentFile;
        if (path != null) Pet.SaveTo(path);
    }

    /// <summary>The samples belong to the installation: changes to them are saved elsewhere.</summary>
    static bool IsSample(string path) => Path.GetDirectoryName(Path.GetFullPath(path)) == Path.Combine(AppContext.BaseDirectory, "samples");

    async Task<bool> MayDiscard()
    {
        if (!Pet.Dirty) return true;
        switch (await Ask("The program has changes that are not saved.", "Save", "Don't save", "Cancel"))
        {
            case 0: await Save(false); return !Pet.Dirty;
            case 1: return true;
            default: return false;
        }
    }

    async Task<IStorageFolder?> TapeStart()
    {
        Directory.CreateDirectory(Pet.Tapes.Folder);
        return await StorageProvider.TryGetFolderFromPathAsync(Pet.Tapes.Folder);
    }

    async Task<string?> PickOpen()
    {
        var files = await StorageProvider.OpenFilePickerAsync(new() { Title = "Load a BASIC program", FileTypeFilter = [BasicFiles, AllFiles], SuggestedStartLocation = await TapeStart() });
        return files.FirstOrDefault()?.TryGetLocalPath();
    }

    async Task<string?> PickSave()
    {
        var file = await StorageProvider.SaveFilePickerAsync(new()
        {
            Title = "Save the program as text", DefaultExtension = "bas", FileTypeChoices = [BasicFiles], SuggestedStartLocation = await TapeStart(),
            SuggestedFileName = Path.GetFileName(Pet.CurrentFile) ?? "program.bas", ShowOverwritePrompt = true,
        });
        return file?.TryGetLocalPath();
    }

    async Task ShowTapeFolder()
    {
        Directory.CreateDirectory(Pet.Tapes.Folder);
        await Launcher.LaunchDirectoryInfoAsync(new DirectoryInfo(Pet.Tapes.Folder));
    }

    async Task ChooseTapeFolder()
    {
        var picked = await StorageProvider.OpenFolderPickerAsync(new() { Title = "Folder for SAVE and LOAD", SuggestedStartLocation = await TapeStart() });
        if (picked.FirstOrDefault()?.TryGetLocalPath() is not { } folder) return;
        _settings.TapeFolder = folder;
        Pet.Tapes = new(folder);
        _settings.Save();
    }

    async Task Copy(string text)
    {
        if (Clipboard != null) await Clipboard.SetTextAsync(text);
    }

    async Task Paste()
    {
        if (Clipboard == null || await Clipboard.TryGetTextAsync() is not { Length: > 0 } text) return;
        if (Pet.Running) Pet.Keyboard.Type(Petscii.Decode(text, Pet.Screen.LowerCase, true));     // answers an INPUT
        else AtPrompt(() => Pet.Paste(text));
    }

    public void ShowAbout() => new AboutWindow(this).ShowDialog(this);

    void ShowHelp()
    {
        if (_help == null)
        {
            _help = new();
            _help.Closed += (_, _) => _help = null;
            _help.Show(this);
        }
        else _help.Activate();
    }

    /// <summary>A small message box. Gives the number of the button, or the last one if the box is closed.</summary>
    async Task<int> Ask(string message, params string[] buttons)
    {
        int result = buttons.Length - 1;
        var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, HorizontalAlignment = HorizontalAlignment.Right };
        var box = new Window
        {
            Title = "PET Simulator", SizeToContent = SizeToContent.WidthAndHeight, CanResize = false, ShowInTaskbar = false,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Content = new StackPanel
            {
                Margin = new Thickness(20), Spacing = 18,
                Children = { new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap, MaxWidth = 420 }, row },
            },
        };
        for (int i = 0; i < buttons.Length; i++)
        {
            int n = i;
            var b = new Button { Content = buttons[i], MinWidth = 80, HorizontalContentAlignment = HorizontalAlignment.Center, IsDefault = i == 0, IsCancel = i == buttons.Length - 1 };
            b.Click += (_, _) => { result = n; box.Close(); };
            row.Children.Add(b);
        }
        await box.ShowDialog(this);
        return result;
    }

    protected override void OnClosing(WindowClosingEventArgs e)
    {
        base.OnClosing(e);
        if (_closeAnyway || !Pet.Dirty) return;
        e.Cancel = true;
        Do(async () =>
        {
            if (!await MayDiscard()) return;
            _closeAnyway = true;
            Close();
        });
    }
}
