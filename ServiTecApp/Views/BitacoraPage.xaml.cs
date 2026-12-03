using ServiTecApp.ViewModels;

namespace ServiTecApp.Views;

public partial class BitacoraPage : ContentPage
{
    public BitacoraPage(BitacoraViewModel vm)
    {
        InitializeComponent();
        BindingContext = vm;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (BindingContext is BitacoraViewModel vm)
            await vm.CargarBitacoraCommand.ExecuteAsync(null);
    }
}
