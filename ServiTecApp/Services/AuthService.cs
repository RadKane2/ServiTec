using System.Net.Http;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

namespace ServiTecApp.Services;

public class AuthService
{
    private readonly HttpClient _http;
    private readonly SesionActual _sesion;

    public AuthService(HttpClient http, SesionActual sesion)
    {
        _http = http;
        _sesion = sesion;
    }

    public async Task<bool> LoginAsync(string usuario, string clave)
    {
        var respuesta = await _http.PostAsJsonAsync("api/auth/login", new { usuario, clave });
        if (!respuesta.IsSuccessStatusCode) return false;

        var datos = await respuesta.Content.ReadFromJsonAsync<RespuestaLogin>();
        if (datos?.Token is null) return false;

        // Cifrado en el llavero seguro del sistema operativo
        await SecureStorage.Default.SetAsync("servitec_token", datos.Token);
        await SecureStorage.Default.SetAsync("servitec_especialidad", datos.Especialidad);

        _sesion.TecnicoId = datos.TecnicoId;
        _sesion.Nombre = datos.Nombre;
        _sesion.Rol = datos.Rol;
        _sesion.Especialidad = datos.Especialidad;

        Preferences.Default.Set("ServiTecUltimoUsuario", usuario);
        return true;
    }

    /// <summary>
    /// Si existe un JWT válido y no expirado en SecureStorage, restaura la sesión
    /// leyendo los claims del propio token (permite abrir la app en modo avión).
    /// </summary>
    public async Task<bool> IntentarRestaurarSesionAsync()
    {
        try
        {
            var token = await SecureStorage.Default.GetAsync("servitec_token");
            if (string.IsNullOrWhiteSpace(token)) return false;

            var partes = token.Split('.');
            if (partes.Length != 3) return false;

            string base64 = partes[1].Replace('-', '+').Replace('_', '/');
            while (base64.Length % 4 != 0) base64 += "=";

            var jsonBytes = Convert.FromBase64String(base64);
            using var doc = JsonDocument.Parse(Encoding.UTF8.GetString(jsonBytes));
            var root = doc.RootElement;

            if (root.TryGetProperty("exp", out var expProp))
            {
                var expiraUtc = DateTimeOffset.FromUnixTimeSeconds(expProp.GetInt64()).UtcDateTime;
                if (expiraUtc <= DateTime.UtcNow)
                {
                    CerrarSesion();
                    return false;
                }
            }

            if (!root.TryGetProperty("tecnico_id", out var idProp) ||
                !int.TryParse(idProp.GetString(), out int tecnicoId))
            {
                return false;
            }

            _sesion.TecnicoId = tecnicoId;
            _sesion.Nombre = root.TryGetProperty("nombre", out var nomProp) ? nomProp.GetString() ?? "" : "";

            // ClaimTypes.Role viaja con su URI estándar o como "role"
            string rol = "tecnico";
            foreach (var prop in root.EnumerateObject())
            {
                if (prop.Name.EndsWith("/role", StringComparison.OrdinalIgnoreCase) ||
                    prop.Name.Equals("role", StringComparison.OrdinalIgnoreCase))
                {
                    rol = prop.Value.GetString() ?? "tecnico";
                    break;
                }
            }
            _sesion.Rol = rol;
            _sesion.Especialidad = await SecureStorage.Default.GetAsync("servitec_especialidad") ?? "Soporte de Campo";
            return true;
        }
        catch
        {
            return false;
        }
    }

    public async Task<string?> ObtenerTokenAsync()
        => await SecureStorage.Default.GetAsync("servitec_token");

    public void CerrarSesion()
    {
        SecureStorage.Default.Remove("servitec_token");
        SecureStorage.Default.Remove("servitec_especialidad");
        _sesion.TecnicoId = 0;
        _sesion.Nombre = string.Empty;
        _sesion.Rol = string.Empty;
        _sesion.Especialidad = string.Empty;
    }

    private record RespuestaLogin(string Token, int TecnicoId, string Nombre, string Rol, string Especialidad);
}
