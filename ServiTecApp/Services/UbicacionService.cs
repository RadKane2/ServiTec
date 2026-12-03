namespace ServiTecApp.Services;

public class UbicacionService
{
    public async Task<Location?> ObtenerUbicacionActualAsync()
    {
        try
        {
            var estado = await Permissions.CheckStatusAsync<Permissions.LocationWhenInUse>();
            if (estado != PermissionStatus.Granted)
                estado = await Permissions.RequestAsync<Permissions.LocationWhenInUse>();

            if (estado != PermissionStatus.Granted)
                return null;

            var solicitud = new GeolocationRequest(GeolocationAccuracy.Medium, TimeSpan.FromSeconds(5));
            return await Geolocation.Default.GetLocationAsync(solicitud);
        }
        catch
        {
            // En escritorio con ubicación apagada o sin GPS devolvemos null sin romper la jornada
            return null;
        }
    }
}
