using System.Diagnostics;
using System.Net.Http;
using System.Net.Http.Headers;

namespace ServiTecApp.Services;

// DebuggerNonUserCode evita que el depurador de Visual Studio pause aquí
// antes de que la excepción llegue al try/catch del ViewModel (ej. en Modo Avión o Timeout).
[DebuggerNonUserCode]
public class AuthHandler : DelegatingHandler
{
    private readonly SesionActual _sesion;

    public AuthHandler(SesionActual sesion)
    {
        _sesion = sesion;
    }

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage peticion, CancellationToken ct)
    {
        var token = await SecureStorage.Default.GetAsync("servitec_token");
        if (!string.IsNullOrEmpty(token))
        {
            peticion.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        var respuesta = await base.SendAsync(peticion, ct);

        // Si el token expiró o fue invalidado (401), cerramos sesión y regresamos al Login
        if (respuesta.StatusCode == System.Net.HttpStatusCode.Unauthorized)
        {
            SecureStorage.Default.Remove("servitec_token");
            _sesion.TecnicoId = 0;
            _sesion.Nombre = string.Empty;
            _sesion.Rol = string.Empty;

            if (Shell.Current is not null)
            {
                await MainThread.InvokeOnMainThreadAsync(async () =>
                    await Shell.Current.GoToAsync("//LoginPage"));
            }
        }

        return respuesta;
    }
}
