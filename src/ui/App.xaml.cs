using Microsoft.UI.Xaml;
using Windows.Graphics;
using System.IO;

namespace HandTrackerOverrideBridge;

public partial class App : Application
{
    private Window? _window;

    public App()
    {
        UnhandledException += (_, e) => WriteStartupError($"{e.Exception}\\nHRESULT=0x{e.Exception.HResult:X8}\\nINNER={e.Exception.InnerException}");
        InitializeComponent();
    }

    private static void WriteStartupError(string message)
    {
        try { File.WriteAllText(Path.Combine(AppContext.BaseDirectory, "startup-error.txt"), message); } catch { }
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        try
        {
            _window = new MainWindow();
            _window.Activate();
            _window.AppWindow.Resize(new SizeInt32(900, 760));
        }
        catch (Exception e) { WriteStartupError(e.ToString()); throw; }
    }
}
