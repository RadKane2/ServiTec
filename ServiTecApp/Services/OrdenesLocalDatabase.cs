using SQLite;
using ServiTecApp.Models;

namespace ServiTecApp.Services;

/// <summary>
/// Persistencia local en SQLite con soporte Offline-Sync:
/// guarda copia local para sobrevivir reinicios sin red y encola cambios hechos en modo avión.
/// </summary>
public class OrdenesLocalDatabase
{
    private SQLiteAsyncConnection? _database;
    private readonly string _dbPath = Path.Combine(FileSystem.AppDataDirectory, "servitec_local.db3");

    private async Task InitAsync()
    {
        if (_database is not null) return;
        _database = new SQLiteAsyncConnection(_dbPath);
        await _database.CreateTableAsync<OrdenServicio>();
    }

    public async Task<List<OrdenServicio>> ObtenerPendientesSyncAsync(int tecnicoId)
    {
        await InitAsync();
        return await _database!.Table<OrdenServicio>()
            .Where(o => o.TecnicoId == tecnicoId && o.PendienteSync)
            .ToListAsync();
    }

    public async Task GuardarOrdenLocalAsync(OrdenServicio orden)
    {
        await InitAsync();
        await _database!.InsertOrReplaceAsync(orden);
    }

    public async Task<OrdenServicio?> ObtenerOrdenLocalAsync(int id)
    {
        await InitAsync();
        return await _database!.Table<OrdenServicio>()
            .Where(o => o.Id == id)
            .FirstOrDefaultAsync();
    }

    public async Task GuardarCopiaLocalAsync(int tecnicoId, List<OrdenServicio> ordenesServidor)
    {
        await InitAsync();
        var previas = await _database!.Table<OrdenServicio>()
            .Where(o => o.TecnicoId == tecnicoId && !o.PendienteSync)
            .ToListAsync();

        foreach (var p in previas)
            await _database.DeleteAsync(p);

        foreach (var nueva in ordenesServidor)
        {
            var localExistente = await ObtenerOrdenLocalAsync(nueva.Id);
            // No pisar cambios locales que aún estén pendientes de subir
            if (localExistente is { PendienteSync: true })
                continue;

            nueva.PendienteSync = false;
            await _database.InsertOrReplaceAsync(nueva);
        }
    }

    public async Task<List<OrdenServicio>> ObtenerCopiaLocalAsync(int tecnicoId)
    {
        await InitAsync();
        return await _database!.Table<OrdenServicio>()
            .Where(o => o.TecnicoId == tecnicoId)
            .OrderByDescending(o => o.ModificadoEn)
            .ToListAsync();
    }
}
