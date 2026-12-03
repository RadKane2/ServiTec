using Microsoft.EntityFrameworkCore;

namespace ServiTec.Api.Datos;

public class ServiTecContext : DbContext
{
    public ServiTecContext(DbContextOptions<ServiTecContext> opciones)
        : base(opciones) { }

    public DbSet<OrdenServicio> Ordenes => Set<OrdenServicio>();
    public DbSet<Tecnico> Tecnicos => Set<Tecnico>();
    public DbSet<Guardia> Guardias => Set<Guardia>();

    protected override void OnModelCreating(ModelBuilder modelo)
    {
        // Índice compuesto para acelerar consultas por técnico y estado
        modelo.Entity<OrdenServicio>()
            .HasIndex(o => new { o.TecnicoId, o.Estado });

        // Índice único filtrado en PostgreSQL: un técnico solo puede tener UNA guardia abierta a la vez
        modelo.Entity<Guardia>()
            .HasIndex(g => g.TecnicoId)
            .HasFilter("\"FechaFin\" IS NULL")
            .IsUnique();

        // Hashes BCrypt reales (factor 11) para la contraseña del curso: ServiTec123
        modelo.Entity<Tecnico>().HasData(
            new Tecnico
            {
                Id = 1,
                Usuario = "carlos",
                Activo = true,
                Nombre = "Carlos Méndez",
                Especialidad = "Climatización y Refrigeración",
                Telefono = "3312345678",
                FechaRegistro = new DateTime(2026, 1, 15, 0, 0, 0, DateTimeKind.Utc),
                ClaveHash = "$2a$11$/ZK9QMdjwRaMigvn8ZaYbuHVPWm2BqJqG7AYeyrtc/G6qAc7JpXBW",
                Rol = "tecnico"
            },
            new Tecnico
            {
                Id = 2,
                Usuario = "elena",
                Activo = true,
                Nombre = "Elena Ríos",
                Especialidad = "Redes y CCTV",
                Telefono = "3398765432",
                FechaRegistro = new DateTime(2026, 1, 15, 0, 0, 0, DateTimeKind.Utc),
                ClaveHash = "$2a$11$zJ8KcRv5Kp2H8cuCxpJeneyk3uHlKpVjrEHwR0tBfPZbTZocZRiHG",
                Rol = "tecnico"
            },
            new Tecnico
            {
                Id = 3,
                Usuario = "admin",
                Activo = true,
                Nombre = "Roberto Salazar",
                Especialidad = "Coordinación de Campo",
                Telefono = "3355550000",
                FechaRegistro = new DateTime(2026, 1, 15, 0, 0, 0, DateTimeKind.Utc),
                ClaveHash = "$2a$11$0/4c8ae1FIhCo9mI3FzFP.diaTKSwZT4X/lO6Upo0aRnJHWcPDvhi",
                Rol = "supervisor"
            }
        );

        modelo.Entity<OrdenServicio>().HasData(
            new OrdenServicio
            {
                Id = 1,
                TecnicoId = 1,
                Folio = "OS-101",
                Cliente = "Panadería La Espiga",
                Direccion = "Av. Vallarta 1420, Col. Americana",
                Equipo = "Cámara Frigorífica Industrial Bohn",
                DescripcionFalla = "No baja de 12 °C y el compresor hace ruido intermitente.",
                Estado = EstadoOrden.Programada,
                Latitud = 20.6748,
                Longitud = -103.3682,
                ModificadoEn = new DateTime(2026, 11, 28, 15, 0, 0, DateTimeKind.Utc)
            },
            new OrdenServicio
            {
                Id = 2,
                TecnicoId = 1,
                Folio = "OS-102",
                Cliente = "Consultorio Dental Sonrisa",
                Direccion = "Calle Rubén Darío 512, Providencia",
                Equipo = "Minisplit Inverter Mirage 2 Ton",
                DescripcionFalla = "Gotea agua hacia el interior y marca código E4.",
                Estado = EstadoOrden.EnDiagnostico,
                DiagnosticoTecnico = "Drenaje obstruido y sensor de pozo descalibrado.",
                Latitud = 20.6895,
                Longitud = -103.3841,
                ModificadoEn = new DateTime(2026, 11, 29, 17, 30, 0, DateTimeKind.Utc)
            },
            new OrdenServicio
            {
                Id = 3,
                TecnicoId = 1,
                Folio = "OS-103",
                Cliente = "Restaurante El Patio",
                Direccion = "Av. Chapultepec Sur 280",
                Equipo = "Fabricador de Hielo Scotsman",
                DescripcionFalla = "No corta el ciclo de congelación.",
                Estado = EstadoOrden.Reparada,
                DiagnosticoTecnico = "Se reemplazó termostato de corte y se lavó condensador.",
                Latitud = 20.6712,
                Longitud = -103.3688,
                ModificadoEn = new DateTime(2026, 11, 29, 20, 15, 0, DateTimeKind.Utc)
            },
            new OrdenServicio
            {
                Id = 4,
                TecnicoId = 2,
                Folio = "OS-201",
                Cliente = "Notaría Pública 14",
                Direccion = "Av. Américas 890, Piso 3",
                Equipo = "Switch PoE Ubiquiti 24 Puertos",
                DescripcionFalla = "Tres cámaras IP del estacionamiento perdieron señal.",
                Estado = EstadoOrden.Programada,
                Latitud = 20.6920,
                Longitud = -103.3745,
                ModificadoEn = new DateTime(2026, 11, 29, 16, 0, 0, DateTimeKind.Utc)
            },
            new OrdenServicio
            {
                Id = 5,
                TecnicoId = 2,
                Folio = "OS-202",
                Cliente = "Bodega Textil del Occidente",
                Direccion = "Calz. Independencia Norte 1150",
                Equipo = "DVR Hikvision 16 Canales",
                DescripcionFalla = "Pitido constante por fallo de disco duro.",
                Estado = EstadoOrden.Reparada,
                DiagnosticoTecnico = "Se instaló disco WD Purple 4TB y se inicializó grabación.",
                Latitud = 20.6985,
                Longitud = -103.3320,
                ModificadoEn = new DateTime(2026, 11, 28, 19, 45, 0, DateTimeKind.Utc)
            }
        );
    }
}
