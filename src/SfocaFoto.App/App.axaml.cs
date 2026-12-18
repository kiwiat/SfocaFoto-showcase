using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using SfocaFoto.App.Views;

namespace SfocaFoto.App;

public partial class App : Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var window = new MainWindow();
            desktop.MainWindow = window;
            // "Apri con…" dal file manager: il percorso arriva come primo argomento.
            if (desktop.Args is [var path, ..] && File.Exists(path))
                window.Opened += (_, _) => window.OpenPath(path);
        }

        base.OnFrameworkInitializationCompleted();
    }
}
