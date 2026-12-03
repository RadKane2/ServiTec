using System.Collections.ObjectModel;
using System.Net.Http;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ServiTecApp.Models;
using ServiTecApp.Services;

namespace ServiTecApp.ViewModels;

public partial class NuevaOrdenViewModel : ObservableObject
{
    private readonly ApiOrdenesService _api;
    private readonly SesionActual _sesion;
    private readonly UbicacionService _ubicacion;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(CrearOrdenCommand))]
    private string _cliente = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(CrearOrdenCommand))]
    private string _direccion = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(CrearOrdenCommand))]
    private string _equipo = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(CrearOrdenCommand))]
    private string _descripcionFalla = string.Empty;

    [ObservableProperty] private Tecnico? _tecnicoSeleccionado;
    [ObservableProperty] private string _mensajeError = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(CrearOrdenCommand))]
    private bool _isGuardando;

    public bool EsSupervisor => _sesion.EsSupervisor;

    public ObservableCollection<Tecnico> TecnicosDisponibles { get; } = new();

    public NuevaOrdenViewModel(ApiOrdenesService api, SesionActual sesion, UbicacionService ubicacion)
    {
        _api = api;
        _sesion = sesion;
        _ubicacion = ubicacion;
    }

    public async Task InicializarAsync()
    {
        if (!EsSupervisor) return;

        try
        {
            var lista = await _api.ObtenerTecnicosAsync();
            TecnicosDisponibles.Clear();
            foreach (var t in lista)
                TecnicosDisponibles.Add(t);

            TecnicoSeleccionado = TecnicosDisponibles.FirstOrDefault(t => t.Id == _sesion.TecnicoId)
                                  ?? TecnicosDisponibles.FirstOrDefault();
        }
        catch
        {
            // Si falla cargar catálogo opcional, se asignará al usuario en sesión
        }
    }

    private bool PuedeCrearOrden()
        => !IsGuardando
           && !string.IsNullOrWhiteSpace(Cliente)
           && !string.IsNullOrWhiteSpace(Direccion)
           && !string.IsNullOrWhiteSpace(Equipo)
           && !string.IsNullOrWhiteSpace(DescripcionFalla);

    [RelayCommand(CanExecute = nameof(PuedeCrearOrden))]
    private async Task CrearOrdenAsync()
    {
        IsGuardando = true;
        MensajeError = string.Empty;

        try
        {
            var ubicacionActual = await _ubicacion.ObtenerUbicacionActualAsync();

            var nueva = new OrdenServicio
            {
                Cliente = Cliente.Trim(),
                Direccion = Direccion.Trim(),
                Equipo = Equipo.Trim(),
                DescripcionFalla = DescripcionFalla.Trim(),
                TecnicoId = (EsSupervisor && TecnicoSeleccionado is not null)
                    ? TecnicoSeleccionado.Id
                    : _sesion.TecnicoId,
                Latitud = ubicacionActual?.Latitude,
                Longitud = ubicacionActual?.Longitude
            };

            await _api.CrearOrdenAsync(nueva);
            await Shell.Current.GoToAsync("..");
        }
        catch (HttpRequestException ex)
        {
            MensajeError = $"No se pudo crear la orden: {ex.Message}";
        }
        catch (TaskCanceledException)
        {
            MensajeError = "Tiempo de espera agotado al guardar en el servidor.";
        }
        catch (Exception ex)
        {
            MensajeError = $"Error al guardar: {ex.Message}";
        }
        finally
        {
            IsGuardando = false;
        }
    }
}
