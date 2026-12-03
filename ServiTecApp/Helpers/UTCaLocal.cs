namespace ServiTecApp.Helpers;

public static class UTCaLocal
{
    public static DateTime AHoraLocal(this DateTime fecha)
    {
        var utc = fecha.Kind == DateTimeKind.Unspecified
            ? DateTime.SpecifyKind(fecha, DateTimeKind.Utc)
            : fecha.ToUniversalTime();
        return utc.ToLocalTime();
    }
}
