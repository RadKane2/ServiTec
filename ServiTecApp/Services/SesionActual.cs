namespace ServiTecApp.Services;

public class SesionActual
{
    // 0 = nadie ha iniciado sesión. Lo llena AuthService al recibir respuesta del servidor.
    public int TecnicoId { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Rol { get; set; } = string.Empty;
    public string Especialidad { get; set; } = string.Empty;

    public bool EsSupervisor => string.Equals(Rol, "supervisor", StringComparison.OrdinalIgnoreCase);
}
