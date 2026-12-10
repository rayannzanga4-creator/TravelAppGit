using System.Globalization;
using System.Windows.Data;

namespace TravelApp.App.Services;

// Convertit la photo stockée en base (tableau d'octets)
// en image que WPF peut afficher dans une liste.
public class ConvertisseurPhoto : IValueConverter
{
    public object? Convert(
        object? valeur,
        Type typeCible,
        object? parametre,
        CultureInfo culture)
    {
        return OutilsPhoto.VersImage(valeur as byte[]);
    }

    public object ConvertBack(
        object? valeur,
        Type typeCible,
        object? parametre,
        CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
