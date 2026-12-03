using CommunityToolkit.Maui;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ServiTecApp.Services;
using ServiTecApp.ViewModels;
using ServiTecApp.Views;

namespace ServiTecApp;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .UseMauiCommunityToolkit()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
            });

#if DEBUG
        builder.Logging.AddDebug();
#endif

        // Estado compartido y persistencia local SQLite (Singleton)
        builder.Services.AddSingleton<SplashPage>();
        builder.Services.AddSingleton<SesionActual>();
        builder.Services.AddSingleton<OrdenesLocalDatabase>();
        builder.Services.AddSingleton<UbicacionService>();

        // Handler que adjunta automáticamente Authorization: Bearer <token>
        builder.Services.AddTransient<AuthHandler>();

        // Clientes HTTP protegidos con token JWT
        builder.Services.AddHttpClient<ApiOrdenesService>(client =>
        {
            client.BaseAddress = new Uri(ApiConfig.BaseUrl);
            client.Timeout = TimeSpan.FromSeconds(10);
        }).AddHttpMessageHandler<AuthHandler>();

        builder.Services.AddHttpClient<ApiGuardiasService>(client =>
        {
            client.BaseAddress = new Uri(ApiConfig.BaseUrl);
            client.Timeout = TimeSpan.FromSeconds(10);
        }).AddHttpMessageHandler<AuthHandler>();

        // Cliente HTTP de Login (sin AuthHandler porque aún no existe token al autenticar)
        builder.Services.AddHttpClient<AuthService>(client =>
        {
            client.BaseAddress = new Uri(ApiConfig.BaseUrl);
            client.Timeout = TimeSpan.FromSeconds(10);
        });

        // ViewModels y Páginas (Transient)
        builder.Services.AddTransient<LoginViewModel>();
        builder.Services.AddTransient<LoginPage>();

        builder.Services.AddTransient<OrdenesViewModel>();
        builder.Services.AddTransient<OrdenesPage>();

        builder.Services.AddTransient<NuevaOrdenViewModel>();
        builder.Services.AddTransient<NuevaOrdenPage>();

        builder.Services.AddTransient<OrdenDetalleViewModel>();
        builder.Services.AddTransient<OrdenDetallePage>();

        builder.Services.AddTransient<BitacoraViewModel>();
        builder.Services.AddTransient<BitacoraPage>();

        return builder.Build();
    }
}
