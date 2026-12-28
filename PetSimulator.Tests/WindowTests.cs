using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using PetSimulator.Core;
using Xunit;

namespace PetSimulator.Tests;

public static class HeadlessApp
{
    public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<App>().UseSkia().UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false });
}

/// <summary>Drives the real window without a display. Set PET_SHOTS to a folder to get pictures of it.</summary>
public sealed class WindowTests
{
    static async Task Until(MainWindow w, Func<bool> done)
    {
        for (int i = 0; i < 500 && !done(); i++) await Task.Delay(10);
        Assert.True(done(), "The screen shows:\n" + w.Pet.Screen.GetText());
    }

    static void Shot(Window w, string name)
    {
        Dispatcher.UIThread.RunJobs();
        AvaloniaHeadlessPlatform.ForceRenderTimerTick(2);
        var frame = w.CaptureRenderedFrame();
        Assert.NotNull(frame);
        if (Environment.GetEnvironmentVariable("PET_SHOTS") is { Length: > 0 } folder) frame.Save(Path.Combine(folder, name + ".png"), PngBitmapEncoderOptions.Default);
    }

    static void Type(Window w, string text)
    {
        foreach (string line in text.Split('\n'))
        {
            w.KeyTextInput(line);
            w.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, null);
            w.KeyRelease(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, null);
        }
    }

    [Fact]
    public async Task TypeRunStopAndSave()
    {
        string folder = Path.Combine(Path.GetTempPath(), "pet-window-" + Guid.NewGuid().ToString("N"));
        using var session = HeadlessUnitTestSession.StartNew(typeof(HeadlessApp));
        try
        {
            await session.Dispatch(async () =>
            {
                var w = new MainWindow(new Settings { TapeFolder = folder, PetSpeed = false, Graphics = true });
                w.Show();
                await Until(w, () => w.Pet.CursorOn);
                Type(w, "10 for i=1 to 5\n20 print \"HELLO\";i\n30 next\nrun");
                await Until(w, () => w.Pet.Screen.GetText().Contains("HELLO 5"));
                Assert.Equal("10 FOR I=1 TO 5\n20 PRINT \"HELLO\";I\n30 NEXT\n", w.Pet.GetProgramText());
                await Task.Delay(300);
                Assert.StartsWith("●", w.Title);
                Shot(w, "typed");

                Type(w, "save\"hello\"");
                await Until(w, () => !w.Pet.Dirty);
                Assert.True(File.Exists(Path.Combine(folder, "HELLO.bas")));

                // Shift+S is a heart, and Esc stops a running program
                w.KeyPress(Key.S, RawInputModifiers.Shift, PhysicalKey.S, "S");
                w.KeyTextInput("S");
                w.KeyRelease(Key.S, RawInputModifiers.None, PhysicalKey.S, "s");
                w.KeyRelease(Key.LeftShift, RawInputModifiers.None, PhysicalKey.ShiftLeft, null);
                await Until(w, () => w.Pet.Screen.GetText().Contains('♥'));
                w.KeyPress(Key.Enter, RawInputModifiers.Shift, PhysicalKey.Enter, null);
                w.KeyRelease(Key.LeftShift, RawInputModifiers.None, PhysicalKey.ShiftLeft, null);

                w.Pet.Keyboard.Request(() => w.Pet.LoadFromWindow(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "samples", "maze.bas")), "maze.bas"));
                w.KeyPress(Key.F5, RawInputModifiers.None, PhysicalKey.F5, null);
                await Until(w, () => w.Pet.Running);
                await Task.Delay(300);
                Shot(w, "maze");
                w.KeyPress(Key.Escape, RawInputModifiers.None, PhysicalKey.Escape, null);
                await Until(w, () => !w.Pet.Running);

                w.KeyPress(Key.F1, RawInputModifiers.None, PhysicalKey.F1, null);
                var help = Assert.Single(w.OwnedWindows);
                Shot(help, "guide");
                help.Close();

                w.ShowAbout();
                var about = Assert.Single(w.OwnedWindows);
                Shot(about, "about");
                about.Close();

                // All characters
                w.Pet.Keyboard.Request(() =>
                {
                    w.Pet.Screen.Clear();
                    for (int i = 0; i < 256; i++) w.Pet.Memory[Screen.Base + i / 32 * 80 + i % 32 + 4] = (byte)i;
                    w.Pet.Screen.Row = 22;
                });
                await Task.Delay(100);
                Shot(w, "chars");
                w.Pet.Screen.LowerCase = true;
                await Task.Delay(300);
                Shot(w, "chars-lower");
                w.Close();
                Assert.False(w.IsVisible);
                return true;             // a result selects the Dispatch overload that waits for this code
            }, CancellationToken.None);
        }
        finally { if (Directory.Exists(folder)) Directory.Delete(folder, true); }
    }

    [Fact]
    public void EveryGuideExampleRuns()
    {
        // The programs in the guide must at least be accepted by the PET
        string guide = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "HOWTO.md")).ReplaceLineEndings("\n");
        var blocks = guide.Split("```\n").Where((_, i) => i % 2 == 1).ToArray();
        Assert.True(blocks.Length > 10);
        string folder = Path.Combine(Path.GetTempPath(), "pet-guide-" + Guid.NewGuid().ToString("N"));
        try
        {
            foreach (string block in blocks)
            {
                var pet = new BasicMachine(new TapeFolder(folder));
                pet.Keyboard.NonInteractive = true;
                pet.LoadFromWindow(block.Replace("\nRUN\n", "\n"), null);
                pet.Keyboard.Type("5\r6\r7\r");
                using var stop = new Timer(_ => pet.Keyboard.Stop(), null, 300, -1);
                pet.Enter("RUN");
                Assert.DoesNotContain("ERROR", pet.Screen.GetText());
            }
        }
        finally { if (Directory.Exists(folder)) Directory.Delete(folder, true); }
    }
}
