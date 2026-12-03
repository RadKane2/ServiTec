using System.Globalization;
using ServiTecApp.Models;

namespace ServiTecApp.Converters;

public class EstadoOrdenATextoConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value switch
        {
            EstadoOrden.Reparada      => "✅ Reparada",
            EstadoOrden.EnDiagnostico => "🔍 En revisión",
            EstadoOrden.NoResuelta    => "⚠️ No resuelta",
            _                         => "📅 Programada"
        };
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
