namespace ServiTecApp.Models;

public class Guardia
{
    public int Id { get; set; }
    public int TecnicoId { get; set; }
    public DateTime FechaInicio { get; set; }
    public DateTime? FechaFin { get; set; }
}
