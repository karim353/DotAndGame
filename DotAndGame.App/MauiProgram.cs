using Microsoft.AspNetCore.Components.WebView.Maui;

namespace DotAndGame.App;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder().UseMauiApp<GameApplication>();
        builder.Services.AddMauiBlazorWebView();
        return builder.Build();
    }
}
