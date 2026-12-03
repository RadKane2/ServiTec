using System.Collections.ObjectModel;
using System.Net;
using System.Net.Http;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ServiTecApp.Helpers;
using ServiTecApp.Models;
using ServiTecApp.Services;

namespace ServiTecApp.ViewModels;

public partial class BitacoraViewModel : ObservableObject
{
    private readonly ApiOrdenesService _api;
    private readonly SesionActual _sesion;

    [ObservableProperty] private int _reparadasSemana;
    [ObservableProperty] private int _reparadasMes;
    [ObservableProperty] private string _rolActualTexto = string.Empty;
    [ObservableProperty] private string _mensajeEstado = string.Empty;
    [ObservableProperty] private string _mensajeSupervisor = string.Empty;
    [ObservableProperty] private bool _estaCargando;

    public ObservableCollection<OrdenServicio> ReparadasDelMes { get; } = new();
    public ObservableCollection<OrdenServicio> OrdenesGlobalesSupervisor { get; } = new();

    public BitacoraViewModel(ApiOrdenesService api, SesionActual sesion)
    {
        _api = api;
        _sesion = sesion;
    }

    [RelayCommand]
    private async Task CargarBitacoraAsync()
    {
        try
        {
            EstaCargando = true;
            MensajeEstado = string.Empty;
            RolActualTexto = $"Usuario: {_sesion.Nombre} · Rol activo en token: {_sesion.Rol}";

            var todasMias = await _api.ObtenerOrdenesAsync();

            // Comparación en calendario local convirtiendo ModificadoEn (UTC) con AHoraLocal()
            var ahoraLocal = DateTime.Now;
            var desdeSemana = ahoraLocal.AddDays(-7);
            var desdeMes = new DateTime(ahoraLocal.Year, ahoraLocal.Month, 1);

            ReparadasSemana = todasMias.Count(o =>
                o.Estado == EstadoOrden.Reparada &&
                o.ModificadoEn.AHoraLocal() >= desdeSemana);

            var delMes = todasMias
                .Where(o => o.Estado == EstadoOrden.Reparada && o.ModificadoEn.AHoraLocal() >= desdeMes)
                .OrderByDescending(o => o.ModificadoEn)
                .ToList();

            ReparadasMes = delMes.Count;

            ReparadasDelMes.Clear();
            foreach (var o in delMes)
                ReparadasDelMes.Add(o);

            if (_sesion.EsSupervisor)
            {
                await ConsultarTableroSupervisorAsync();
            }
            else
            {
                OrdenesGlobalesSupervisor.Clear();
                MensajeSupervisor = "Iniciaste sesión como 'tecnico'. Si intentas consultar el tablero global de supervisor abajo, la API responderá 403 Forbidden.";
            }
        }
        catch (HttpRequestException ex)
        {
            MensajeEstado = $"Error de red al cargar bitácora: {ex.Message}";
        }
        catch (TaskCanceledException)
        {
            MensajeEstado = "Tiempo de espera agotado al consultar bitácora.";
        }
        finally
        {
            EstaCargando = false;
        }
    }

    // Demuestra en vivo autorización por roles: 200 OK para "supervisor", 403 Forbidden para "tecnico"
    [RelayCommand]
    private async Task ConsultarTableroSupervisorAsync()
    {
        try
        {
            EstaCargando = true;
            var globales = await _api.ObtenerTodasSupervisorAsync();
            OrdenesGlobalesSupervisor.Clear();
            foreach (var o in globales)
                OrdenesGlobalesSupervisor.Add(o);

            MensajeSupervisor = $"Acceso Supervisor autorizado (200 OK): viendo {globales.Count} órdenes totales del taller.";
        }
        catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.Forbidden)
        {
            OrdenesGlobalesSupervisor.Clear();
            MensajeSupervisor = "⛔ Acceso denegado por la API (403 Forbidden): tu token tiene rol 'tecnico' y este endpoint exige rol 'supervisor'.";
        }
        catch (HttpRequestException ex)
        {
            MensajeSupervisor = $"Error de red: {ex.Message}";
        }
        catch (TaskCanceledException)
        {
            MensajeSupervisor = "Tiempo de espera agotado.";
        }
        finally
        {
            EstaCargando = false;
        }
    }
}
