using ServiTecApp.ViewModels;

namespace ServiTecApp.Views;

public partial class OrdenDetallePage : ContentPage
{
    public OrdenDetallePage(OrdenDetalleViewModel vm)
    {
        InitializeComponent();
        BindingContext = vm;
    }
}
