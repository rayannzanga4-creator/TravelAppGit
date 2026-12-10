using System.Windows.Controls;
using Microsoft.Extensions.DependencyInjection;
using TravelApp.App.ViewModels;
using TravelApp.Core.Services;

namespace TravelApp.App.Vues;

// La page "Destinations" : pays, villes et lieux touristiques.
public partial class PageDestinations : UserControl
{
    private readonly VueModeleDestinations _vueModele;

    public PageDestinations()
    {
        InitializeComponent();

        // On récupère les services depuis le conteneur global.
        var service = App.Hote.Services.GetRequiredService<ServiceDestinations>();
        var geocodage = App.Hote.Services.GetRequiredService<ServiceGeocodage>();

        _vueModele = new VueModeleDestinations(service, geocodage);
        DataContext = _vueModele;

        // On charge les données quand la page apparaît.
        Loaded += async (_, _) => await _vueModele.ChargerAsync();
    }
}
