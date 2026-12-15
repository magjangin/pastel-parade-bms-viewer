using Avalonia;
using PastelParadeBmsViewer.Services;

namespace PastelParadeBmsViewer;

internal sealed class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        if (args.Length > 0 && args[0] == "--verify")
        {
            string root = args.Length > 1 ? args[1] : PastelParadeScanner.DefaultGamePath;
            PastelParadeScanner.RunVerifyCli(root);
            return;
        }

        BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
    }

    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .WithInterFont()
            .LogToTrace();
}
