using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace ServiTec.Api.Migrations
{
    /// <inheritdoc />
    public partial class InicialServiTec : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Guardias",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    TecnicoId = table.Column<int>(type: "integer", nullable: false),
                    FechaInicio = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    FechaFin = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Guardias", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Ordenes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    TecnicoId = table.Column<int>(type: "integer", nullable: false),
                    Folio = table.Column<string>(type: "text", nullable: false),
                    Cliente = table.Column<string>(type: "text", nullable: false),
                    Direccion = table.Column<string>(type: "text", nullable: false),
                    Equipo = table.Column<string>(type: "text", nullable: false),
                    DescripcionFalla = table.Column<string>(type: "text", nullable: false),
                    Estado = table.Column<int>(type: "integer", nullable: false),
                    DiagnosticoTecnico = table.Column<string>(type: "text", nullable: true),
                    ModificadoEn = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Latitud = table.Column<double>(type: "double precision", nullable: true),
                    Longitud = table.Column<double>(type: "double precision", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Ordenes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Tecnicos",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Usuario = table.Column<string>(type: "text", nullable: false),
                    Activo = table.Column<bool>(type: "boolean", nullable: false),
                    Nombre = table.Column<string>(type: "text", nullable: false),
                    Especialidad = table.Column<string>(type: "text", nullable: false),
                    Telefono = table.Column<string>(type: "text", nullable: false),
                    FechaRegistro = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ClaveHash = table.Column<string>(type: "text", nullable: false),
                    Rol = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Tecnicos", x => x.Id);
                });

            migrationBuilder.InsertData(
                table: "Ordenes",
                columns: new[] { "Id", "Cliente", "DescripcionFalla", "DiagnosticoTecnico", "Direccion", "Equipo", "Estado", "Folio", "Latitud", "Longitud", "ModificadoEn", "TecnicoId" },
                values: new object[,]
                {
                    { 1, "Panadería La Espiga", "No baja de 12 °C y el compresor hace ruido intermitente.", null, "Av. Vallarta 1420, Col. Americana", "Cámara Frigorífica Industrial Bohn", 0, "OS-101", 20.674800000000001, -103.3682, new DateTime(2026, 11, 28, 15, 0, 0, 0, DateTimeKind.Utc), 1 },
                    { 2, "Consultorio Dental Sonrisa", "Gotea agua hacia el interior y marca código E4.", "Drenaje obstruido y sensor de pozo descalibrado.", "Calle Rubén Darío 512, Providencia", "Minisplit Inverter Mirage 2 Ton", 1, "OS-102", 20.689499999999999, -103.3841, new DateTime(2026, 11, 29, 17, 30, 0, 0, DateTimeKind.Utc), 1 },
                    { 3, "Restaurante El Patio", "No corta el ciclo de congelación.", "Se reemplazó termostato de corte y se lavó condensador.", "Av. Chapultepec Sur 280", "Fabricador de Hielo Scotsman", 2, "OS-103", 20.671199999999999, -103.36879999999999, new DateTime(2026, 11, 29, 20, 15, 0, 0, DateTimeKind.Utc), 1 },
                    { 4, "Notaría Pública 14", "Tres cámaras IP del estacionamiento perdieron señal.", null, "Av. Américas 890, Piso 3", "Switch PoE Ubiquiti 24 Puertos", 0, "OS-201", 20.692, -103.3745, new DateTime(2026, 11, 29, 16, 0, 0, 0, DateTimeKind.Utc), 2 },
                    { 5, "Bodega Textil del Occidente", "Pitido constante por fallo de disco duro.", "Se instaló disco WD Purple 4TB y se inicializó grabación.", "Calz. Independencia Norte 1150", "DVR Hikvision 16 Canales", 2, "OS-202", 20.698499999999999, -103.33199999999999, new DateTime(2026, 11, 28, 19, 45, 0, 0, DateTimeKind.Utc), 2 }
                });

            migrationBuilder.InsertData(
                table: "Tecnicos",
                columns: new[] { "Id", "Activo", "ClaveHash", "Especialidad", "FechaRegistro", "Nombre", "Rol", "Telefono", "Usuario" },
                values: new object[,]
                {
                    { 1, true, "$2a$11$/ZK9QMdjwRaMigvn8ZaYbuHVPWm2BqJqG7AYeyrtc/G6qAc7JpXBW", "Climatización y Refrigeración", new DateTime(2026, 1, 15, 0, 0, 0, 0, DateTimeKind.Utc), "Carlos Méndez", "tecnico", "3312345678", "carlos" },
                    { 2, true, "$2a$11$zJ8KcRv5Kp2H8cuCxpJeneyk3uHlKpVjrEHwR0tBfPZbTZocZRiHG", "Redes y CCTV", new DateTime(2026, 1, 15, 0, 0, 0, 0, DateTimeKind.Utc), "Elena Ríos", "tecnico", "3398765432", "elena" },
                    { 3, true, "$2a$11$0/4c8ae1FIhCo9mI3FzFP.diaTKSwZT4X/lO6Upo0aRnJHWcPDvhi", "Coordinación de Campo", new DateTime(2026, 1, 15, 0, 0, 0, 0, DateTimeKind.Utc), "Roberto Salazar", "supervisor", "3355550000", "admin" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Guardias_TecnicoId",
                table: "Guardias",
                column: "TecnicoId",
                unique: true,
                filter: "\"FechaFin\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Ordenes_TecnicoId_Estado",
                table: "Ordenes",
                columns: new[] { "TecnicoId", "Estado" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Guardias");

            migrationBuilder.DropTable(
                name: "Ordenes");

            migrationBuilder.DropTable(
                name: "Tecnicos");
        }
    }
}
