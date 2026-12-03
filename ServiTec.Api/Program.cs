using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using ServiTec.Api.Datos;

var builder = WebApplication.CreateBuilder(args);

var nombreBase = builder.Configuration["BaseActiva"] ?? "ServiTec";
var cadena = builder.Configuration.GetConnectionString(nombreBase)
    ?? throw new InvalidOperationException(
        $"Falta la cadena de conexión '{nombreBase}'. Configúrala en user-secrets o variables de entorno.");

var jwtClaveTexto = builder.Configuration["Jwt:Clave"]
    ?? throw new InvalidOperationException(
        "Falta 'Jwt:Clave'. Configúrala en user-secrets o variables de entorno.");

builder.Services.AddDbContext<ServiTecContext>(opciones =>
    opciones.UseNpgsql(cadena));

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(opciones =>
    {
        opciones.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(jwtClaveTexto))
        };
    });

builder.Services.AddAuthorization();

var app = builder.Build();

// Orden obligatorio: primero autenticar identidad, después autorizar permisos
app.UseAuthentication();
app.UseAuthorization();

// --- Health Check público (útil para despertar el contenedor en Render) ---
app.MapGet("/api/salud", () =>
    Results.Ok(new { servicio = "ServiTec.Api", estado = "ok", horaUtc = DateTime.UtcNow }))
    .AllowAnonymous();

// --- Autenticación: emite JWT firmado con HS256 (8 horas) ---
app.MapPost("/api/auth/login", async (PeticionLogin peticion, ServiTecContext db, IConfiguration config) =>
{
    var tecnico = await db.Tecnicos
        .FirstOrDefaultAsync(t => t.Usuario == peticion.Usuario && t.Activo);

    // Mismo 401 si no existe o si la contraseña no coincide (evita enumeración de usuarios)
    if (tecnico is null || !BCrypt.Net.BCrypt.Verify(peticion.Clave, tecnico.ClaveHash))
    {
        return Results.Unauthorized();
    }

    var claveSecreta = config["Jwt:Clave"]
        ?? throw new InvalidOperationException("Falta Jwt:Clave en la configuración.");
    var claveFirma = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(claveSecreta));

    var token = new JwtSecurityToken(
        issuer: config["Jwt:Issuer"],
        audience: config["Jwt:Audience"],
        claims: new[]
        {
            new Claim("tecnico_id", tecnico.Id.ToString()),
            new Claim("nombre", tecnico.Nombre),
            new Claim(ClaimTypes.Role, tecnico.Rol)
        },
        expires: DateTime.UtcNow.AddHours(8),
        signingCredentials: new SigningCredentials(claveFirma, SecurityAlgorithms.HmacSha256));

    return Results.Ok(new
    {
        token = new JwtSecurityTokenHandler().WriteToken(token),
        tecnicoId = tecnico.Id,
        nombre = tecnico.Nombre,
        rol = tecnico.Rol,
        especialidad = tecnico.Especialidad
    });
})
.AllowAnonymous();

// --- Catálogo de Técnicos: proyecta DTO sin exponer jamás ClaveHash ---
app.MapGet("/api/tecnicos", async (ServiTecContext db) =>
    await db.Tecnicos
        .Where(t => t.Activo)
        .OrderBy(t => t.Nombre)
        .Select(t => new
        {
            t.Id,
            t.Usuario,
            t.Nombre,
            t.Especialidad,
            t.Telefono,
            t.Rol,
            t.FechaRegistro
        })
        .ToListAsync())
    .RequireAuthorization();

// --- Órdenes de Servicio: la identidad sale siempre del token firmado ---
app.MapGet("/api/ordenes", async (ClaimsPrincipal usuario, ServiTecContext db) =>
{
    if (!int.TryParse(usuario.FindFirstValue("tecnico_id"), out int tecnicoId))
        return Results.Unauthorized();

    var lista = await db.Ordenes
        .Where(o => o.TecnicoId == tecnicoId)
        .OrderByDescending(o => o.ModificadoEn)
        .ToListAsync();

    return Results.Ok(lista);
})
.RequireAuthorization();

// --- Endpoint exclusivo de Supervisor: responde 403 Forbidden a un rol "tecnico" ---
app.MapGet("/api/ordenes/todas", async (ServiTecContext db) =>
    await db.Ordenes
        .OrderByDescending(o => o.ModificadoEn)
        .ToListAsync())
    .RequireAuthorization(politica => politica.RequireRole("supervisor"));

// --- Detalle de orden: 404 (no 403) si pertenece a otro técnico ---
app.MapGet("/api/ordenes/{id:int}", async (int id, ClaimsPrincipal usuario, ServiTecContext db) =>
{
    if (!int.TryParse(usuario.FindFirstValue("tecnico_id"), out int tecnicoId))
        return Results.Unauthorized();

    bool esSupervisor = usuario.IsInRole("supervisor");
    var orden = await db.Ordenes.FirstOrDefaultAsync(o =>
        o.Id == id && (esSupervisor || o.TecnicoId == tecnicoId));

    return orden is null ? Results.NotFound() : Results.Ok(orden);
})
.RequireAuthorization();

// --- CRUD Crear orden (POST) ---
app.MapPost("/api/ordenes", async (OrdenServicio nueva, ClaimsPrincipal usuario, ServiTecContext db) =>
{
    if (!int.TryParse(usuario.FindFirstValue("tecnico_id"), out int tecnicoId))
        return Results.Unauthorized();

    if (string.IsNullOrWhiteSpace(nueva.Cliente) ||
        string.IsNullOrWhiteSpace(nueva.Direccion) ||
        string.IsNullOrWhiteSpace(nueva.Equipo) ||
        string.IsNullOrWhiteSpace(nueva.DescripcionFalla))
    {
        return Results.BadRequest("Cliente, dirección, equipo y descripción de falla son obligatorios.");
    }

    bool esSupervisor = usuario.IsInRole("supervisor");

    nueva.Id = 0; // El Id lo asigna PostgreSQL
    // Si es técnico normal, la orden queda asignada a él mismo desde el token; el supervisor puede asignarla
    nueva.TecnicoId = (esSupervisor && nueva.TecnicoId > 0) ? nueva.TecnicoId : tecnicoId;
    nueva.Estado = EstadoOrden.Programada;
    nueva.ModificadoEn = DateTime.UtcNow;

    if (string.IsNullOrWhiteSpace(nueva.Folio))
        nueva.Folio = $"OS-{DateTime.UtcNow:MMdd}-{Random.Shared.Next(100, 999)}";

    db.Ordenes.Add(nueva);
    await db.SaveChangesAsync();

    return Results.Created($"/api/ordenes/{nueva.Id}", nueva);
})
.RequireAuthorization();

// --- CRUD Actualizar orden y estado (PUT) ---
app.MapPut("/api/ordenes/{id:int}", async (int id, OrdenServicio cambios, ClaimsPrincipal usuario, ServiTecContext db) =>
{
    if (!int.TryParse(usuario.FindFirstValue("tecnico_id"), out int tecnicoId))
        return Results.Unauthorized();

    bool esSupervisor = usuario.IsInRole("supervisor");
    var actual = await db.Ordenes.FirstOrDefaultAsync(o =>
        o.Id == id && (esSupervisor || o.TecnicoId == tecnicoId));

    if (actual is null) return Results.NotFound(); // No existe o no es tuya -> 404

    if (string.IsNullOrWhiteSpace(cambios.Cliente) ||
        string.IsNullOrWhiteSpace(cambios.Direccion) ||
        string.IsNullOrWhiteSpace(cambios.Equipo))
    {
        return Results.BadRequest("Cliente, dirección y equipo no pueden quedar vacíos.");
    }

    // Regla de dominio validada también en servidor: Reparada o NoResuelta exigen dictamen >= 10 caracteres
    if ((cambios.Estado == EstadoOrden.Reparada || cambios.Estado == EstadoOrden.NoResuelta) &&
        (cambios.DiagnosticoTecnico?.Trim().Length ?? 0) < 10)
    {
        return Results.BadRequest("El diagnóstico o motivo debe tener al menos 10 caracteres.");
    }

    actual.Cliente            = cambios.Cliente.Trim();
    actual.Direccion          = cambios.Direccion.Trim();
    actual.Equipo             = cambios.Equipo.Trim();
    actual.DescripcionFalla   = cambios.DescripcionFalla.Trim();
    actual.Estado             = cambios.Estado;
    actual.DiagnosticoTecnico = cambios.DiagnosticoTecnico;
    actual.Latitud            = cambios.Latitud;
    actual.Longitud           = cambios.Longitud;
    actual.ModificadoEn       = DateTime.UtcNow; // Hora oficial en UTC sellada por el servidor
    // No modificamos actual.TecnicoId en un PUT normal para impedir robo/reasignación no autorizada

    await db.SaveChangesAsync();
    return Results.Ok(actual);
})
.RequireAuthorization();

// --- CRUD Eliminar orden (DELETE) con regla de negocio de cobro/garantía ---
app.MapDelete("/api/ordenes/{id:int}", async (int id, ClaimsPrincipal usuario, ServiTecContext db) =>
{
    if (!int.TryParse(usuario.FindFirstValue("tecnico_id"), out int tecnicoId))
        return Results.Unauthorized();

    bool esSupervisor = usuario.IsInRole("supervisor");
    var actual = await db.Ordenes.FirstOrDefaultAsync(o =>
        o.Id == id && (esSupervisor || o.TecnicoId == tecnicoId));

    if (actual is null) return Results.NotFound();

    // Regla de negocio: una orden ya Reparada es evidencia de garantía y liquidación
    if (actual.Estado == EstadoOrden.Reparada)
    {
        return Results.Conflict("Una orden reparada no se puede eliminar porque es registro de garantía y cobro.");
    }

    db.Ordenes.Remove(actual);
    await db.SaveChangesAsync();
    return Results.NoContent();
})
.RequireAuthorization();

// --- Guardias (Check-in / Check-out del técnico en servidor) ---
app.MapGet("/api/guardias", async (ClaimsPrincipal usuario, ServiTecContext db) =>
{
    if (!int.TryParse(usuario.FindFirstValue("tecnico_id"), out int tecnicoId))
        return Results.Unauthorized();

    var lista = await db.Guardias
        .Where(g => g.TecnicoId == tecnicoId)
        .OrderByDescending(g => g.FechaInicio)
        .ToListAsync();

    return Results.Ok(lista);
})
.RequireAuthorization();

app.MapPost("/api/guardias", async (ClaimsPrincipal usuario, ServiTecContext db) =>
{
    if (!int.TryParse(usuario.FindFirstValue("tecnico_id"), out int tecnicoId))
        return Results.Unauthorized();

    bool yaAbierta = await db.Guardias
        .AnyAsync(g => g.TecnicoId == tecnicoId && g.FechaFin == null);
    if (yaAbierta)
        return Results.Conflict("El técnico ya tiene una guardia activa.");

    var nueva = new Guardia
    {
        TecnicoId = tecnicoId,
        FechaInicio = DateTime.UtcNow,
        FechaFin = null
    };

    db.Guardias.Add(nueva);
    await db.SaveChangesAsync();
    return Results.Created($"/api/guardias/{nueva.Id}", nueva);
})
.RequireAuthorization();

app.MapPut("/api/guardias/{id:int}/cerrar", async (int id, ClaimsPrincipal usuario, ServiTecContext db) =>
{
    if (!int.TryParse(usuario.FindFirstValue("tecnico_id"), out int tecnicoId))
        return Results.Unauthorized();

    var guardia = await db.Guardias
        .FirstOrDefaultAsync(g => g.Id == id && g.TecnicoId == tecnicoId);

    if (guardia is null) return Results.NotFound();
    if (guardia.FechaFin is not null) return Results.Conflict("La guardia ya estaba cerrada.");

    guardia.FechaFin = DateTime.UtcNow;
    await db.SaveChangesAsync();
    return Results.Ok(guardia);
})
.RequireAuthorization();

app.Run();

// Declaraciones de tipo después de app.Run()
public record PeticionLogin(string Usuario, string Clave);
