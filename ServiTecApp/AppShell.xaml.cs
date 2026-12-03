using ServiTecApp.Views;

namespace ServiTecApp;

public partial class AppShell : Shell
{
    public AppShell()
    {
        InitializeComponent();
        Routing.RegisterRoute(nameof(OrdenDetallePage), typeof(OrdenDetallePage));
        Routing.RegisterRoute(nameof(NuevaOrdenPage), typeof(NuevaOrdenPage));
    }
}
