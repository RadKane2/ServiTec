using System.Net.Http;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ServiTecApp.Services;
using ServiTecApp.Views;

namespace ServiTecApp.ViewModels;

public partial class LoginViewModel : ObservableObject
{
    private readonly AuthService _auth;

    // Recuerda el último usuario que inició sesión en este dispositivo
    [ObservableProperty] private string _usuario = Preferences.Default.Get("ServiTecUltimoUsuario", "");
    [ObservableProperty] private string _clave = "";
    [ObservableProperty] private string _mensajeError = "";
    [ObservableProperty] private bool _estaEntrando;

    public LoginViewModel(AuthService auth)
    {
        _auth = auth;
    }

    [RelayCommand]
    private async Task IniciarSesionAsync()
    {
        if (string.IsNullOrWhiteSpace(Usuario) || string.IsNullOrWhiteSpace(Clave))
        {
            MensajeError = "Ingresa tu usuario y contraseña.";
            return;
        }

        try
        {
            EstaEntrando = true;
            MensajeError = string.Empty;

            if (await _auth.LoginAsync(Usuario.Trim(), Clave))
            {
                Clave = string.Empty;
                await Shell.Current.GoToAsync($"//{nameof(OrdenesPage)}");
            }
            else
            {
                MensajeError = "Usuario o contraseña incorrectos.";
            }
        }
        catch (HttpRequestException)
        {
            MensajeError = "No se pudo conectar con el servidor de ServiTec.";
        }
        catch (TaskCanceledException)
        {
            MensajeError = "Tiempo de espera agotado al conectar con el servidor.";
        }
        finally
        {
            EstaEntrando = false;
        }
    }
}
