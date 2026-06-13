using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Themes.Fluent;

namespace MoodTale;

// File 1/4 — application entry point
class Program
{
    [STAThread]
    public static void Main(string[] args) => Build()
        .StartWithClassicDesktopLifetime(args);

    public static AppBuilder Build()
        => AppBuilder.Configure<App>()
            .UsePlatformDetect()
#if DEBUG
            .WithDeveloperTools()
#endif
            .WithInterFont()
            .LogToTrace();
}

public class App : Application
{
    public override void OnFrameworkInitializationCompleted()
    {
        Styles.Add(new FluentTheme());
        AppServices.Init();

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            desktop.MainWindow = new AuthWindow();

        base.OnFrameworkInitializationCompleted();
    }
}
