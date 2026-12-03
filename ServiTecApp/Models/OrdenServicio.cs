using System.Text.Json.Serialization;
using SQLite;

namespace ServiTecApp.Models;

public class OrdenServicio
{
    [PrimaryKey]
    public int Id { get; set; }

    public int TecnicoId { get; set; }
    public string Folio { get; set; } = string.Empty;
    public string Cliente { get; set; } = string.Empty;
    public string Direccion { get; set; } = string.Empty;
    public string Equipo { get; set; } = string.Empty;
    public string DescripcionFalla { get; set; } = string.Empty;
    public EstadoOrden Estado { get; set; } = EstadoOrden.Programada;
    public string? DiagnosticoTecnico { get; set; }
    public DateTime ModificadoEn { get; set; } = DateTime.UtcNow;
    public double? Latitud { get; set; }
    public double? Longitud { get; set; }

    // Bandera de sincronización offline: SÍ se guarda en SQLite local, NO viaja por JSON a la API
    [JsonIgnore]
    public bool PendienteSync { get; set; }

    // Dato exclusivo de interfaz: no se guarda en SQLite ni viaja por JSON
    [Ignore]
    [JsonIgnore]
    public string DistanciaTexto { get; set; } = string.Empty;
}
