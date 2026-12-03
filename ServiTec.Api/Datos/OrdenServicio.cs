namespace ServiTec.Api.Datos;

public enum EstadoOrden
{
    Programada = 0,
    EnDiagnostico = 1,
    Reparada = 2,
    NoResuelta = 3
}

public class OrdenServicio
{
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
}
