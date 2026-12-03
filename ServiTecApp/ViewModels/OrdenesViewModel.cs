using System.Collections.ObjectModel;
using System.Globalization;
using System.Net.Http;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ServiTecApp.Helpers;
using ServiTecApp.Models;
using ServiTecApp.Services;
using ServiTecApp.Views;

namespace ServiTecApp.ViewModels;

public partial class OrdenesViewModel : ObservableObject
{
    private readonly ApiOrdenesService _apiOrdenes;
    private readonly ApiGuardiasService _apiGuardias;
    private readonly OrdenesLocalDatabase _localDb;
    private readonly AuthService _auth;
    private readonly SesionActual _sesion;
    private readonly UbicacionService _ubicacion;

    private List<OrdenServicio> _todasLasOrdenes = new();

    [ObservableProperty] private string _saludo = string.Empty;
    [ObservableProperty] private string _subtituloRol = string.Empty;
    [ObservableProperty] private string _fechaFormateada = string.Empty;
    [ObservableProperty] private int _totalAsignadas;
    [ObservableProperty] private int _totalReparadas;
    [ObservableProperty] private int _totalPendientes;
    [ObservableProperty] private string _filtroEstado = "Todas";
    [ObservableProperty] private string _textoBusqueda = string.Empty;
    [ObservableProperty] private string _mensajeListaVacia = "No tienes órdenes asignadas hoy.";
    [ObservableProperty] private bool _isRefrescando;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TextoBanner))]
    [NotifyPropertyChangedFor(nameof(HayBanner))]
    private string _mensajeEstado = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TextoBanner))]
    [NotifyPropertyChangedFor(nameof(HayBanner))]
    [NotifyPropertyChangedFor(nameof(HayError))]
    private string _mensajeError = string.Empty;

    public bool HayError      => !string.IsNullOrWhiteSpace(MensajeError);
    public string TextoBanner => HayError ? MensajeError : MensajeEstado;
    public bool HayBanner     => !string.IsNullOrWhiteSpace(TextoBanner);

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TextoBotonGuardia))]
    private Guardia? _guardiaActiva;

    public string TextoBotonGuardia => GuardiaActiva is null ? "Iniciar guardia" : "Terminar guardia";

    public ObservableCollection<OrdenServicio> Ordenes { get; } = new();

    public OrdenesViewModel(
        ApiOrdenesService apiOrdenes,
        ApiGuardiasService apiGuardias,
        OrdenesLocalDatabase localDb,
        AuthService auth,
        SesionActual sesion,
        UbicacionService ubicacion)
    {
        _apiOrdenes = apiOrdenes;
        _apiGuardias = apiGuardias;
        _localDb = localDb;
        _auth = auth;
        _sesion = sesion;
        _ubicacion = ubicacion;
    }

    [RelayCommand]
    private async Task RefrescarOrdenesAsync()
    {
        if (_sesion.TecnicoId == 0)
        {
            await Shell.Current.GoToAsync($"//{nameof(LoginPage)}");
            return;
        }

        try
        {
            IsRefrescando = true;
            MensajeError = string.Empty;

            FormarEncabezado();

            // Bonus Offline-Sync: primero sube cualquier cambio guardado en SQLite durante modo avión
            int reconciliadas = await SincronizarPendientesOfflineAsync();

            GuardiaActiva = await _apiGuardias.GetGuardiaAbiertaAsync();
            var ordenes = await _apiOrdenes.ObtenerOrdenesAsync();

            // Actualiza espejo local en SQLite para sobrevivir al cierre de la app o pérdida de señal
            await _localDb.GuardarCopiaLocalAsync(_sesion.TecnicoId, ordenes);

            await CalcularDistanciasYProyectarAsync(ordenes);

            if (reconciliadas > 0)
            {
                MensajeEstado = $"☁️ ¡{reconciliadas} cambio(s) offline reconciliado(s) con el servidor!";
            }
            else
            {
                MensajeEstado = ordenes.Count == 0
                    ? "No tienes órdenes de servicio asignadas."
                    : "Órdenes sincronizadas correctamente.";
            }
        }
        catch (HttpRequestException)
        {
            var copiaLocal = await _localDb.ObtenerCopiaLocalAsync(_sesion.TecnicoId);
            await CalcularDistanciasYProyectarAsync(copiaLocal);
            MensajeError = "Modo sin conexión: operando sobre copia local SQLite. Tus cambios se subirán al reconectar.";
        }
        catch (TaskCanceledException)
        {
            var copiaLocal = await _localDb.ObtenerCopiaLocalAsync(_sesion.TecnicoId);
            await CalcularDistanciasYProyectarAsync(copiaLocal);
            MensajeError = "Tiempo de espera agotado: operando sobre copia local SQLite.";
        }
        catch (Exception ex)
        {
            MensajeError = $"Error al consultar órdenes: {ex.Message}";
        }
        finally
        {
            IsRefrescando = false;
        }

        if (!HayError)
        {
            await Task.Delay(3000);
            MensajeEstado = string.Empty;
        }
    }

    /// <summary>
    /// Estrategia de reconciliación Last-Write-Wins (Última escritura gana):
    /// sube al servidor las órdenes editadas localmente mientras estuvo en modo avión.
    /// </summary>
    private async Task<int> SincronizarPendientesOfflineAsync()
    {
        var pendientes = await _localDb.ObtenerPendientesSyncAsync(_sesion.TecnicoId);
        int subidas = 0;

        foreach (var local in pendientes)
        {
            var actualizada = await _apiOrdenes.ActualizarOrdenAsync(local);
            actualizada.PendienteSync = false;
            await _localDb.GuardarOrdenLocalAsync(actualizada);
            subidas++;
        }

        return subidas;
    }

    private async Task CalcularDistanciasYProyectarAsync(List<OrdenServicio> lista)
    {
        var miUbicacion = await _ubicacion.ObtenerUbicacionActualAsync();

        foreach (var o in lista)
        {
            if (miUbicacion is not null && o.Latitud is not null && o.Longitud is not null)
            {
                double km = Distancia.EnKilometros(
                    miUbicacion.Latitude, miUbicacion.Longitude,
                    o.Latitud.Value, o.Longitud.Value);
                o.DistanciaTexto = $"📍 A {km:F1} km";
            }
            else
            {
                o.DistanciaTexto = "📍 Ubicación sin GPS";
            }
        }

        _todasLasOrdenes = lista;
        TotalAsignadas = _todasLasOrdenes.Count;
        TotalReparadas = _todasLasOrdenes.Count(o => o.Estado == EstadoOrden.Reparada);
        TotalPendientes = _todasLasOrdenes.Count(o =>
            o.Estado == EstadoOrden.Programada || o.Estado == EstadoOrden.EnDiagnostico);

        AplicarFiltros();
    }

    [RelayCommand]
    private async Task AlternarGuardiaAsync()
    {
        try
        {
            IsRefrescando = true;
            MensajeError = string.Empty;

            if (GuardiaActiva is null)
            {
                GuardiaActiva = await _apiGuardias.AbrirGuardiaAsync();
                MensajeEstado = "Guardia iniciada correctamente.";
            }
            else
            {
                await _apiGuardias.CerrarGuardiaAsync(GuardiaActiva.Id);
                GuardiaActiva = null;
                MensajeEstado = "Guardia finalizada correctamente.";
            }
        }
        catch (HttpRequestException ex)  { MensajeError = $"Error de red al cambiar guardia: {ex.Message}"; }
        catch (TaskCanceledException)     { MensajeError = "Tiempo de espera agotado al registrar guardia."; }
        catch (Exception ex)             { MensajeError = $"Error al cambiar guardia: {ex.Message}"; }
        finally { IsRefrescando = false; }
    }

    [RelayCommand]
    private async Task IrANuevaOrdenAsync()
    {
        await Shell.Current.GoToAsync(nameof(NuevaOrdenPage));
    }

    [RelayCommand]
    private async Task CerrarSesionAsync()
    {
        _auth.CerrarSesion();
        await Shell.Current.GoToAsync($"//{nameof(LoginPage)}");
    }

    [RelayCommand]
    private void FiltrarPorEstado(string estado)
    {
        FiltroEstado = estado;
    }

    partial void OnFiltroEstadoChanged(string value) => AplicarFiltros();

    partial void OnTextoBusquedaChanged(string value) => AplicarFiltros();

    private void AplicarFiltros()
    {
        IEnumerable<OrdenServicio> consulta = _todasLasOrdenes;

        consulta = FiltroEstado switch
        {
            "Programadas" => consulta.Where(o => o.Estado == EstadoOrden.Programada),
            "EnRevision"  => consulta.Where(o => o.Estado == EstadoOrden.EnDiagnostico),
            "Reparadas"   => consulta.Where(o => o.Estado == EstadoOrden.Reparada),
            "NoResueltas" => consulta.Where(o => o.Estado == EstadoOrden.NoResuelta),
            _             => consulta
        };

        // Búsqueda robusta: filtra a partir de 4 caracteres reales (después de Trim)
        if (!string.IsNullOrWhiteSpace(TextoBusqueda))
        {
            string termino = TextoBusqueda.Trim();
            if (termino.Length >= 4)
            {
                consulta = consulta.Where(o =>
                    o.Cliente.Contains(termino, StringComparison.OrdinalIgnoreCase) ||
                    o.Equipo.Contains(termino, StringComparison.OrdinalIgnoreCase) ||
                    o.Folio.Contains(termino, StringComparison.OrdinalIgnoreCase));
            }
        }

        Ordenes.Clear();
        foreach (var orden in consulta)
            Ordenes.Add(orden);

        MensajeListaVacia = _todasLasOrdenes.Count == 0
            ? "No tienes órdenes asignadas hoy."
            : "Ninguna orden coincide con el filtro o búsqueda.";
    }

    private void FormarEncabezado()
    {
        string prefijo = DateTime.Now.Hour switch
        {
            < 12 => "Buenos días, ",
            < 20 => "Buenas tardes, ",
            _    => "Buenas noches, "
        };
        Saludo = prefijo + _sesion.Nombre;

        string rolLegible = _sesion.EsSupervisor ? "Supervisor" : "Técnico";
        SubtituloRol = $"{rolLegible} · {_sesion.Especialidad}";

        var cultura = new CultureInfo("es-MX");
        string fechaCruda = DateTime.Now.ToString("dddd d 'de' MMMM", cultura);
        FechaFormateada = char.ToUpper(fechaCruda[0], cultura) + fechaCruda[1..];
    }
}
