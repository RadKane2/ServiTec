using ServiTecApp.Models;

namespace ServiTecApp.Services;

/// <summary>
/// Reglas propias del dominio de Órdenes de Servicio Técnico concentradas en un solo lugar (Ej. 7).
/// Tanto los comandos como el CanExecute de los botones consultan esta clase.
/// </summary>
public static class ReglasOrden
{
    public const int MinimoCaracteresDiagnostico = 10;

    // Solo una orden Programada puede pasar a EnDiagnostico
    public static bool PuedeIniciarDiagnostico(OrdenServicio? orden)
        => orden is not null && orden.Estado == EstadoOrden.Programada;

    // Solo una orden Programada o EnDiagnostico puede marcarse Reparada, y exige diagnóstico >= 10 caracteres
    public static bool PuedeMarcarReparada(OrdenServicio? orden, string? diagnostico)
        => orden is not null
           && (orden.Estado == EstadoOrden.Programada || orden.Estado == EstadoOrden.EnDiagnostico)
           && diagnostico is not null
           && diagnostico.Trim().Length >= MinimoCaracteresDiagnostico;

    // Solo una orden Programada o EnDiagnostico puede marcarse NoResuelta, y exige motivo >= 10 caracteres
    public static bool PuedeMarcarNoResuelta(OrdenServicio? orden, string? diagnostico)
        => orden is not null
           && (orden.Estado == EstadoOrden.Programada || orden.Estado == EstadoOrden.EnDiagnostico)
           && diagnostico is not null
           && diagnostico.Trim().Length >= MinimoCaracteresDiagnostico;

    // Solo una orden NoResuelta puede reabrirse a Programada (una Reparada jamás retrocede)
    public static bool PuedeReabrir(OrdenServicio? orden)
        => orden is not null && orden.Estado == EstadoOrden.NoResuelta;

    // Una orden Reparada no se puede eliminar: es evidencia de garantía y cobro
    public static bool PuedeEliminar(OrdenServicio? orden)
        => orden is not null && orden.Estado != EstadoOrden.Reparada;
}
