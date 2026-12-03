using System.Globalization;
using ServiTecApp.Models;

namespace ServiTecApp.Converters;

public class EstadoOrdenAColorConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        bool oscuro = Application.Current?.RequestedTheme == AppTheme.Dark;

        return value switch
        {
            EstadoOrden.Reparada      => oscuro ? Color.FromArgb("#66BB6A") : Color.FromArgb("#2E7D32"),
            EstadoOrden.EnDiagnostico => oscuro ? Color.FromArgb("#4FC3F7") : Color.FromArgb("#0277BD"),
            EstadoOrden.NoResuelta    => oscuro ? Color.FromArgb("#EF5350") : Color.FromArgb("#C62828"),
            _                         => oscuro ? Color.FromArgb("#FFB74D") : Color.FromArgb("#E36414") // Programada
        };
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
