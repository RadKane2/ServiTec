using ServiTecApp.ViewModels;

namespace ServiTecApp.Views;

public partial class NuevaOrdenPage : ContentPage
{
    public NuevaOrdenPage(NuevaOrdenViewModel vm)
    {
        InitializeComponent();
        BindingContext = vm;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (BindingContext is NuevaOrdenViewModel vm)
            await vm.InicializarAsync();
    }
}
