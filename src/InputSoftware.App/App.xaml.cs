using System.Windows;
using Application = System.Windows.Application;

namespace InputSoftware.App;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        ShutdownMode = ShutdownMode.OnExplicitShutdown;
        ThemeService.Initialize();

        if (e.Args.Contains("--minimized"))
        {
            var window = new MainWindow();
            MainWindow = window;
            // Window stays hidden; its own tray icon was created in the constructor.
        }
        else
        {
            new SplashWindow().Show();
        }
    }
}
