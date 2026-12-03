using ServiTecApp.Models;
using ServiTecApp.ViewModels;

namespace ServiTecApp.Views;

public partial class OrdenesPage : ContentPage
{
    public OrdenesPage(OrdenesViewModel vm)
    {
        InitializeComponent();
        BindingContext = vm;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (BindingContext is OrdenesViewModel vm)
            await vm.RefrescarOrdenesCommand.ExecuteAsync(null);
    }

    private async void OnOrdenTapped(object sender, TappedEventArgs e)
    {
        if (sender is VisualElement { BindingContext: OrdenServicio orden })
        {
            await Shell.Current.GoToAsync($"{nameof(OrdenDetallePage)}?OrdenId={orden.Id}");
        }
    }
}
