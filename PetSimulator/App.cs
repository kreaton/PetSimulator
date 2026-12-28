using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Styling;
using Avalonia.Themes.Fluent;

namespace PetSimulator;

public sealed class App : Application
{
    public override void Initialize()
    {
        Name = "PET Simulator";
        Styles.Add(new FluentTheme());
        RequestedThemeVariant = ThemeVariant.Dark;

        // Only a Mac shows this menu. The system adds Hide and Quit to it.
        var about = new NativeMenuItem("About PET Simulator");
        about.Click += (_, _) => ((ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.MainWindow as MainWindow)?.ShowAbout();
        NativeMenu.SetMenu(this, new NativeMenu { about });
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime d) d.MainWindow = new MainWindow(Settings.Load(), Program.FileToOpen);
        base.OnFrameworkInitializationCompleted();
    }
}
