namespace ServiTecApp.Services;

public static class ApiConfig
{
    // true = API desplegada en Render · false = API local en puerto 5299
    private const bool UsarNube = false;
    private const string UrlNube = "https://servitec-api.onrender.com/";

    public static string BaseUrl => UsarNube
        ? UrlNube
        : DeviceInfo.Platform == DevicePlatform.Android
            ? "http://10.0.2.2:5299/"      // emulador Android -> PC anfitriona
            : "http://localhost:5299/";    // Windows / simulador iOS
}
