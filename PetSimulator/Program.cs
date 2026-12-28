using Avalonia;
using Velopack;

namespace PetSimulator;

static class Program
{
    /// <summary>A program file given on the command line.</summary>
    public static string? FileToOpen { get; private set; }

    [STAThread]
    public static int Main(string[] args)
    {
        // Must be the first thing to run: handles Velopack's install/update/uninstall hooks and may exit the process.
        // It installs an update that was downloaded earlier, but not while another copy is open: that would close it.
        VelopackApp.Build()
            .SetAutoApplyOnStartup(!Updater.IsAnotherCopyRunning())
            .Run();

        FileToOpen = args.Where(File.Exists).Select(Path.GetFullPath).FirstOrDefault();

        // Staying in the install folder, where the Start menu starts the app, would block updates: they rename the folder
        if (Updater.IsInstalled) Environment.CurrentDirectory = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

        Updater.Start(BuildInfo.RepoUrl);
        int result = AppBuilder.Configure<App>().UsePlatformDetect().LogToTrace().StartWithClassicDesktopLifetime([]);
        Updater.InstallOnExit();      // a downloaded update is installed after the app has closed
        return result;
    }
}
