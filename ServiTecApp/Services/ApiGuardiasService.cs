using System.Net.Http;
using System.Net.Http.Json;
using ServiTecApp.Models;

namespace ServiTecApp.Services;

public class ApiGuardiasService
{
    private readonly HttpClient _http;

    public ApiGuardiasService(HttpClient http) => _http = http;

    public async Task<List<Guardia>> ObtenerGuardiasAsync()
        => await _http.GetFromJsonAsync<List<Guardia>>("api/guardias")
           ?? new List<Guardia>();

    public async Task<Guardia?> GetGuardiaAbiertaAsync()
    {
        var guardias = await ObtenerGuardiasAsync();
        return guardias.FirstOrDefault(g => g.FechaFin is null);
    }

    public async Task<Guardia> AbrirGuardiaAsync()
    {
        var resp = await _http.PostAsJsonAsync("api/guardias", new { });
        resp.EnsureSuccessStatusCode();
        return await resp.Content.ReadFromJsonAsync<Guardia>()
               ?? throw new InvalidOperationException("El servidor no devolvió la guardia iniciada.");
    }

    public async Task<Guardia> CerrarGuardiaAsync(int id)
    {
        var resp = await _http.PutAsync($"api/guardias/{id}/cerrar", null);
        resp.EnsureSuccessStatusCode();
        return await resp.Content.ReadFromJsonAsync<Guardia>()
               ?? throw new InvalidOperationException("El servidor no devolvió la guardia cerrada.");
    }
}
