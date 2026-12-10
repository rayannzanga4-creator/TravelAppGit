using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using TravelApp.Core.Modeles;
using TravelApp.Itineraire;

namespace TravelApp.App.Vues;

// Ce petit composant affiche une carte et un trajet.
// La carte elle-même est dessinée en HTML/JavaScript (fichier Ressources/carte.html).
public partial class CarteItineraire : UserControl
{
    private bool _cartePrete;
    private string? _scriptEnAttente;

    public CarteItineraire()
    {
        InitializeComponent();
        Loaded += AuChargement;
    }

    private async void AuChargement(object sender, RoutedEventArgs e)
    {
        Loaded -= AuChargement;

        try
        {
            // Fond sombre pour éviter un flash blanc au démarrage.
            Navigateur.DefaultBackgroundColor = System.Drawing.Color.FromArgb(11, 15, 20);

            await Navigateur.EnsureCoreWebView2Async();

            // Quand la page HTML est chargée, on peut lui envoyer des ordres.
            Navigateur.CoreWebView2.NavigationCompleted += (_, _) =>
            {
                _cartePrete = true;

                if (_scriptEnAttente is not null)
                {
                    _ = Navigateur.ExecuteScriptAsync(_scriptEnAttente);
                }
            };

            var chemin = Path.Combine(AppContext.BaseDirectory, "Ressources", "carte.html");
            Navigateur.CoreWebView2.Navigate(new Uri(chemin).AbsoluteUri);
        }
        catch (Exception ex)
        {
            MessageCarte.Text =
                "La carte n'a pas pu démarrer.\n" +
                "Vérifiez que Microsoft Edge WebView2 est installé.\n\n" + ex.Message;
            MessageCarte.Visibility = Visibility.Visible;
        }
    }

    // Affiche le trajet d'un voyage (ou revient à la vue par défaut si null).
    public async Task AfficherAsync(Voyage? voyage)
    {
        string script;

        if (voyage is null)
        {
            script = "reinitialiser();";
        }
        else
        {
            // On relit les routes alternatives enregistrées au format JSON.
            var alternatives = new List<RouteAlternative>();
            if (!string.IsNullOrWhiteSpace(voyage.AlternativesJson))
            {
                try
                {
                    alternatives = JsonSerializer.Deserialize<List<RouteAlternative>>(
                        voyage.AlternativesJson) ?? new List<RouteAlternative>();
                }
                catch (JsonException)
                {
                    // JSON abîmé : on affiche simplement la route principale.
                }
            }

            // On prépare les données envoyées au JavaScript.
            var donnees = new
            {
                depart = new
                {
                    lon = voyage.VilleDepart.Longitude,
                    lat = voyage.VilleDepart.Latitude,
                    nom = voyage.VilleDepart.Nom,
                },
                arrivee = new
                {
                    lon = voyage.VilleArrivee.Longitude,
                    lat = voyage.VilleArrivee.Latitude,
                    nom = voyage.VilleArrivee.Nom,
                },
                principale = new
                {
                    distance = voyage.DistanceKm ?? 0,
                    duree = voyage.DureeMinutes ?? 0,
                    geometrie = voyage.Geometrie,
                },
                alternatives = alternatives.Select(a => new
                {
                    distance = a.DistanceKm,
                    duree = a.DureeMinutes,
                    geometrie = a.Geometrie,
                }),
            };

            var json = JsonSerializer.Serialize(donnees);
            script = $"afficherVoyage({json});";
        }

        _scriptEnAttente = script;

        if (_cartePrete)
        {
            await Navigateur.ExecuteScriptAsync(script);
        }
    }
}
