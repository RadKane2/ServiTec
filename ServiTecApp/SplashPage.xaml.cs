using ServiTecApp.Services;
using ServiTecApp.Views;

namespace ServiTecApp;

public partial class SplashPage : ContentPage
{
    private readonly AuthService _auth;

    public SplashPage(AuthService auth)
    {
        InitializeComponent();
        _auth = auth;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await Task.Delay(1500);

        bool sesionRestaurada = await _auth.IntentarRestaurarSesionAsync();

        if (Application.Current?.Windows.FirstOrDefault() is Window ventana)
        {
            var shell = new AppShell();
            ventana.Page = shell;

            if (sesionRestaurada)
            {
                await shell.GoToAsync($"//{nameof(OrdenesPage)}");
            }
        }
    }
}
