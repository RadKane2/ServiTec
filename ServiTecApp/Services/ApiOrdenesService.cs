using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using ServiTecApp.Models;

namespace ServiTecApp.Services;

public class ApiOrdenesService
{
    private readonly HttpClient _http;

    public ApiOrdenesService(HttpClient http) => _http = http;

    // Lista propia: "vacío" es resultado normal -> lista vacía
    public async Task<List<OrdenServicio>> ObtenerOrdenesAsync()
    {
        var lista = await _http.GetFromJsonAsync<List<OrdenServicio>>("api/ordenes");
        return lista ?? new List<OrdenServicio>();
    }

    // Exclusivo para rol "supervisor" (responde 403 Forbidden si lo invoca un "tecnico")
    public async Task<List<OrdenServicio>> ObtenerTodasSupervisorAsync()
    {
        var respuesta = await _http.GetAsync("api/ordenes/todas");
        respuesta.EnsureSuccessStatusCode();
        var lista = await respuesta.Content.ReadFromJsonAsync<List<OrdenServicio>>();
        return lista ?? new List<OrdenServicio>();
    }

    public async Task<List<Tecnico>> ObtenerTecnicosAsync()
    {
        var lista = await _http.GetFromJsonAsync<List<Tecnico>>("api/tecnicos");
        return lista ?? new List<Tecnico>();
    }

    // Detalle: 404 significa "no existe o no te pertenece" -> devuelve null sin lanzar excepción
    public async Task<OrdenServicio?> ObtenerOrdenAsync(int id)
    {
        var respuesta = await _http.GetAsync($"api/ordenes/{id}");
        if (respuesta.StatusCode == HttpStatusCode.NotFound)
            return null;

        respuesta.EnsureSuccessStatusCode();
        return await respuesta.Content.ReadFromJsonAsync<OrdenServicio>();
    }

    // CRUD Crear: el contrato promete devolver la orden creada con su Id y Folio reales
    public async Task<OrdenServicio> CrearOrdenAsync(OrdenServicio nueva)
    {
        var respuesta = await _http.PostAsJsonAsync("api/ordenes", nueva);
        respuesta.EnsureSuccessStatusCode();

        return await respuesta.Content.ReadFromJsonAsync<OrdenServicio>()
            ?? throw new InvalidOperationException("El servidor no devolvió la orden creada.");
    }

    // CRUD Actualizar: el contrato promete devolver el objeto actualizado con su ModificadoEn oficial
    public async Task<OrdenServicio> ActualizarOrdenAsync(OrdenServicio orden)
    {
        var respuesta = await _http.PutAsJsonAsync($"api/ordenes/{orden.Id}", orden);
        respuesta.EnsureSuccessStatusCode();

        return await respuesta.Content.ReadFromJsonAsync<OrdenServicio>()
            ?? throw new InvalidOperationException("El servidor no devolvió la orden actualizada.");
    }

    // CRUD Eliminar: 204 No Content o 409 Conflict si ya está Reparada
    public async Task EliminarOrdenAsync(int id)
    {
        var respuesta = await _http.DeleteAsync($"api/ordenes/{id}");
        if (respuesta.StatusCode == HttpStatusCode.Conflict)
        {
            throw new InvalidOperationException(
                "No se puede eliminar una orden reparada porque es registro de garantía y cobro.");
        }

        respuesta.EnsureSuccessStatusCode();
    }
}
