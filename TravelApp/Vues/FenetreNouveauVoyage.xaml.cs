using System.Globalization;
using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using TravelApp.Core.Modeles;
using TravelApp.Core.Services;

namespace TravelApp.App.Vues;

// Petite fenêtre pour créer un voyage.
public partial class FenetreNouveauVoyage : Window
{
    private readonly ServiceVoyages _service;

    // L'identifiant du voyage créé, lisible par la page Voyages.
    public int? VoyageCreeId { get; private set; }

    public FenetreNouveauVoyage()
    {
        InitializeComponent();

        _service = App.Hote.Services.GetRequiredService<ServiceVoyages>();

        // Valeurs de départ simples.
        ChampDate.Text = DateTime.Now.ToString("dd/MM/yyyy");
        ChampHeure.Text = "08:00";
        ChampStatut.ItemsSource = new[] { Constantes.VoyageBrouillon, Constantes.VoyagePublie };
        ChampStatut.SelectedIndex = 0;

        // Désactivé jusqu'à la fin du chargement des listes : deux requêtes
        // simultanées sur le même contexte de base font planter EF Core.
        BoutonCreer.IsEnabled = false;

        Loaded += async (_, _) => await ChargerListesAsync();
    }

    private async Task ChargerListesAsync()
    {
        try
        {
            var villes = await _service.ListerVillesAsync();

            ChampDepart.ItemsSource = villes;
            ChampArrivee.ItemsSource = villes;

            if (villes.Count == 0)
            {
                TexteErreur.Text =
                    "Aucune ville enregistrée. Ajoutez d'abord des villes dans le menu Destinations.";
                return;
            }

            ChampDepart.SelectedIndex = 0;
            ChampArrivee.SelectedIndex = villes.Count > 1 ? 1 : 0;

            ChampVehicule.ItemsSource = await _service.ListerVehiculesAsync();
        }
        catch (Exception ex)
        {
            TexteErreur.Text = "Impossible de charger les listes : " + ex.Message;
        }
        finally
        {
            BoutonCreer.IsEnabled = true;
        }
    }

    private async void Creer_Click(object sender, RoutedEventArgs e)
    {
        TexteErreur.Text = "";

        // ----- Vérifications des champs -----
        if (ChampDepart.SelectedItem is not Ville villeDepart)
        {
            TexteErreur.Text = "Choisissez une ville de départ.";
            return;
        }

        if (ChampArrivee.SelectedItem is not Ville villeArrivee)
        {
            TexteErreur.Text = "Choisissez une ville d'arrivée.";
            return;
        }

        if (!DateTime.TryParseExact(
                ChampDate.Text.Trim(),
                "dd/MM/yyyy",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var date))
        {
            TexteErreur.Text = "La date doit être au format jj/mm/aaaa (exemple : 24/12/2026).";
            return;
        }

        if (!TimeSpan.TryParseExact(
                ChampHeure.Text.Trim(),
                @"hh\:mm",
                CultureInfo.InvariantCulture,
                out var heure))
        {
            TexteErreur.Text = "L'heure doit être au format hh:mm (exemple : 08:30).";
            return;
        }

        var dateDepart = date.Date + heure;

        if (date.Date < DateTime.Today)
        {
            TexteErreur.Text = "La date de départ ne peut pas être dans le passé.";
            return;
        }

        // On accepte "15000", "15 000" ou "15000.50".
        var tarifTexte = ChampTarif.Text
            .Replace(" ", "")
            .Replace("\u00A0", "")
            .Replace("\u202F", "")
            .Replace(',', '.');

        if (!decimal.TryParse(tarifTexte, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var tarif))
        {
            TexteErreur.Text = "Le tarif doit être un nombre (exemple : 15000).";
            return;
        }

        if (!int.TryParse(ChampPlaces.Text.Trim(), out var places) || places <= 0)
        {
            TexteErreur.Text = "Le nombre de places doit être un entier supérieur à zéro.";
            return;
        }

        var vehicule = ChampVehicule.SelectedItem as Vehicule;
        var statut = ChampStatut.SelectedItem as string ?? Constantes.VoyageBrouillon;

        // ----- Création (le calcul d'itinéraire peut prendre quelques secondes) -----
        BoutonCreer.IsEnabled = false;
        BoutonCreer.Content = "Calcul de l'itinéraire…";

        try
        {
            var voyage = await _service.CreerAsync(
                villeDepart.Id,
                villeArrivee.Id,
                dateDepart,
                tarif,
                places,
                vehicule?.Id,
                statut);

            VoyageCreeId = voyage.Id;
            DialogResult = true;
        }
        catch (Exception ex)
        {
            TexteErreur.Text = ex.Message;
        }
        finally
        {
            BoutonCreer.IsEnabled = true;
            BoutonCreer.Content = "Créer le voyage";
        }
    }

    private void Annuler_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }
}
