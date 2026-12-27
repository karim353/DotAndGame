using Microsoft.AspNetCore.Components.WebView.Maui;
#if WINDOWS
using Microsoft.Web.WebView2.Core;
#endif
using DotAndGame.App.Components.Layout;

namespace DotAndGame.App;

public sealed partial class GameApplication : Application
{
    public GameApplication()
    {
        InitializeComponent();
    }

#if WINDOWS
    internal static CoreWebView2? Web;
#endif

    protected override Window CreateWindow(IActivationState? activationState)
    {
        var view = new BlazorWebView
        {
            HostPage = "wwwroot/index.html"
        };
        view.RootComponents.Add(new RootComponent { Selector = "#app", ComponentType = typeof(GameShell) });
#if WINDOWS
        view.BlazorWebViewInitialized += (_, args) => Web = args.WebView.CoreWebView2;
#endif
        string? seat = Environment.GetCommandLineArgs().FirstOrDefault(arg => arg.StartsWith("--seat="))?[7..];
        var window = new Window(new ContentPage { Content = view, BackgroundColor = Color.FromArgb("#100A10") })
        {
            Title = seat == null ? "DotAndGame" : $"DotAndGame · Игрок {seat}" + (seat == "1" ? " · Хост" : ""),
            MinimumWidth = 960,
            MinimumHeight = 600
        };
        return window;
    }

#if WINDOWS
    internal static void Fullscreen(bool on)
    {
        if (Current?.Windows.FirstOrDefault()?.Handler?.PlatformView is Microsoft.UI.Xaml.Window native)
        {
            native.AppWindow.SetPresenter(on ? Microsoft.UI.Windowing.AppWindowPresenterKind.FullScreen : Microsoft.UI.Windowing.AppWindowPresenterKind.Overlapped);
        }
    }

    internal static async Task CaptureAsync(string folder, string name)
    {
        if (Web == null)
        {
            return;
        }

        Directory.CreateDirectory(folder);
        using var output = File.Create(Path.Combine(folder, name + ".png"));
        await Web.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png, output.AsRandomAccessStream());
    }
#endif
}
