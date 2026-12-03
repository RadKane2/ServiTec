using System.Net.Http;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ServiTecApp.Models;
using ServiTecApp.Services;

namespace ServiTecApp.ViewModels;

[QueryProperty(nameof(OrdenId), "OrdenId")]
public partial class OrdenDetalleViewModel : ObservableObject
{
    private readonly ApiOrdenesService _api;
    private readonly OrdenesLocalDatabase _localDb;

    [ObservableProperty] private int _ordenId;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(IniciarDiagnosticoCommand))]
    [NotifyCanExecuteChangedFor(nameof(MarcarReparadaCommand))]
    [NotifyCanExecuteChangedFor(nameof(MarcarNoResueltaCommand))]
    [NotifyCanExecuteChangedFor(nameof(ReabrirOrdenCommand))]
    [NotifyCanExecuteChangedFor(nameof(EliminarOrdenCommand))]
    [NotifyCanExecuteChangedFor(nameof(GuardarDatosCommand))]
    private OrdenServicio? _orden;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(GuardarDatosCommand))]
    private string _clienteEdit = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(GuardarDatosCommand))]
    private string _direccionEdit = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(GuardarDatosCommand))]
    private string _equipoEdit = string.Empty;

    [ObservableProperty] private string _fallaEdit = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(MarcarReparadaCommand))]
    [NotifyCanExecuteChangedFor(nameof(MarcarNoResueltaCommand))]
    private string _diagnostico = string.Empty;

    [ObservableProperty] private string _mensajeEstado = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(IniciarDiagnosticoCommand))]
    [NotifyCanExecuteChangedFor(nameof(MarcarReparadaCommand))]
    [NotifyCanExecuteChangedFor(nameof(MarcarNoResueltaCommand))]
    [NotifyCanExecuteChangedFor(nameof(ReabrirOrdenCommand))]
    [NotifyCanExecuteChangedFor(nameof(EliminarOrdenCommand))]
    [NotifyCanExecuteChangedFor(nameof(GuardarDatosCommand))]
    private bool _isGuardando;

    public OrdenDetalleViewModel(ApiOrdenesService api, OrdenesLocalDatabase localDb)
    {
        _api = api;
        _localDb = localDb;
    }

    partial void OnOrdenIdChanged(int value)
    {
        _ = CargarAsync();
    }

    [RelayCommand]
    private async Task CargarAsync()
    {
        try
        {
            MensajeEstado = string.Empty;

            // Si tiene cambios offline pendientes en SQLite, mostramos esa versión local más reciente
            var localPendiente = await _localDb.ObtenerOrdenLocalAsync(OrdenId);
            if (localPendiente is { PendienteSync: true })
            {
                AsignarCampos(localPendiente);
                MensajeEstado = "☁️ Viendo versión local pendiente de sincronizar.";
                return;
            }

            var cargada = await _api.ObtenerOrdenAsync(OrdenId);
            if (cargada is null)
            {
                Orden = null;
                MensajeEstado = "Esta orden no existe o no está asignada a tu usuario.";
                return;
            }

            AsignarCampos(cargada);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            // Modo avión / sin conexión: carga desde SQLite local
            var copiaLocal = await _localDb.ObtenerOrdenLocalAsync(OrdenId);
            if (copiaLocal is not null)
            {
                AsignarCampos(copiaLocal);
                MensajeEstado = "Modo sin conexión: editando sobre SQLite local.";
            }
            else
            {
                MensajeEstado = "Sin conexión y la orden no está en caché local.";
            }
        }
    }

    private void AsignarCampos(OrdenServicio datos)
    {
        ClienteEdit = datos.Cliente;
        DireccionEdit = datos.Direccion;
        EquipoEdit = datos.Equipo;
        FallaEdit = datos.DescripcionFalla;
        Diagnostico = datos.DiagnosticoTecnico ?? string.Empty;
        Orden = datos;
    }

    // --- Métodos CanExecute delegados en ReglasOrden.cs ---
    private bool PuedeGuardarDatos()
        => !IsGuardando && Orden is not null
           && !string.IsNullOrWhiteSpace(ClienteEdit)
           && !string.IsNullOrWhiteSpace(DireccionEdit)
           && !string.IsNullOrWhiteSpace(EquipoEdit);

    private bool PuedeIniciarDiagnostico()
        => !IsGuardando && ReglasOrden.PuedeIniciarDiagnostico(Orden);

    private bool PuedeReparar()
        => !IsGuardando && ReglasOrden.PuedeMarcarReparada(Orden, Diagnostico);

    private bool PuedeNoResolver()
        => !IsGuardando && ReglasOrden.PuedeMarcarNoResuelta(Orden, Diagnostico);

    private bool PuedeReabrir()
        => !IsGuardando && ReglasOrden.PuedeReabrir(Orden);

    private bool PuedeEliminar()
        => !IsGuardando && ReglasOrden.PuedeEliminar(Orden);

    [RelayCommand(CanExecute = nameof(PuedeGuardarDatos))]
    private async Task GuardarDatosAsync()
    {
        if (Orden is null) return;
        await EjecutarActualizacionAsync(Orden.Estado, string.IsNullOrWhiteSpace(Diagnostico) ? Orden.DiagnosticoTecnico : Diagnostico);
    }

    [RelayCommand(CanExecute = nameof(PuedeIniciarDiagnostico))]
    private async Task IniciarDiagnosticoAsync()
        => await EjecutarActualizacionAsync(EstadoOrden.EnDiagnostico, Diagnostico);

    [RelayCommand(CanExecute = nameof(PuedeReparar))]
    private async Task MarcarReparadaAsync()
        => await EjecutarActualizacionAsync(EstadoOrden.Reparada, Diagnostico.Trim());

    [RelayCommand(CanExecute = nameof(PuedeNoResolver))]
    private async Task MarcarNoResueltaAsync()
        => await EjecutarActualizacionAsync(EstadoOrden.NoResuelta, Diagnostico.Trim());

    [RelayCommand(CanExecute = nameof(PuedeReabrir))]
    private async Task ReabrirOrdenAsync()
        => await EjecutarActualizacionAsync(EstadoOrden.Programada, null);

    private async Task EjecutarActualizacionAsync(EstadoOrden nuevoEstado, string? nuevoDiagnostico)
    {
        if (Orden is null || IsGuardando) return;

        IsGuardando = true;
        MensajeEstado = string.Empty;

        Orden.Cliente = ClienteEdit.Trim();
        Orden.Direccion = DireccionEdit.Trim();
        Orden.Equipo = EquipoEdit.Trim();
        Orden.DescripcionFalla = FallaEdit.Trim();
        Orden.Estado = nuevoEstado;
        Orden.DiagnosticoTecnico = nuevoDiagnostico;

        try
        {
            Orden = await _api.ActualizarOrdenAsync(Orden);
            Orden.PendienteSync = false;
            await _localDb.GuardarOrdenLocalAsync(Orden);
            await Shell.Current.GoToAsync("..");
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            // Bonus Modo Avión: guarda en SQLite marcada con PendienteSync = true (hora UTC)
            Orden.ModificadoEn = DateTime.UtcNow;
            Orden.PendienteSync = true;
            await _localDb.GuardarOrdenLocalAsync(Orden);
            await Shell.Current.GoToAsync("..");
        }
        catch (Exception ex)
        {
            MensajeEstado = $"Error inesperado: {ex.Message}";
        }
        finally
        {
            IsGuardando = false;
        }
    }

    [RelayCommand(CanExecute = nameof(PuedeEliminar))]
    private async Task EliminarOrdenAsync()
    {
        if (Orden is null || IsGuardando || Shell.Current is null) return;

        bool confirmar = await Shell.Current.DisplayAlertAsync(
            "Eliminar orden",
            $"¿Seguro que deseas eliminar la orden {Orden.Folio} de {Orden.Cliente}?",
            "Sí, eliminar",
            "Cancelar");

        if (!confirmar) return;

        IsGuardando = true;

        try
        {
            await _api.EliminarOrdenAsync(Orden.Id);
            await Shell.Current.GoToAsync("..");
        }
        catch (HttpRequestException ex)
        {
            MensajeEstado = $"Requiere conexión para eliminar en el servidor: {ex.Message}";
        }
        catch (TaskCanceledException)
        {
            MensajeEstado = "Tiempo de espera agotado al eliminar.";
        }
        catch (Exception ex)
        {
            MensajeEstado = ex.Message;
        }
        finally
        {
            IsGuardando = false;
        }
    }
}
