namespace ServiTec.Api.Datos;

public class Tecnico
{
    public int Id { get; set; }
    public string Usuario { get; set; } = string.Empty;
    public bool Activo { get; set; } = true;
    public string Nombre { get; set; } = string.Empty;
    public string Especialidad { get; set; } = string.Empty;
    public string Telefono { get; set; } = string.Empty;
    public DateTime FechaRegistro { get; set; }
    public string ClaveHash { get; set; } = string.Empty;
    public string Rol { get; set; } = "tecnico"; // "tecnico" o "supervisor"
}
