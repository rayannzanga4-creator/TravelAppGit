using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Extensions.DependencyInjection;
using TravelApp.Core.Modeles;
using TravelApp.Core.Services;

namespace TravelApp.App.Vues;

// La page Véhicules : la flotte de l'agence.
public partial class PageVehicules : UserControl
{
    private readonly ServiceVehicules _service;

    private List<VehiculeSuivi> _tous = new();

    public PageVehicules()
    {
        InitializeComponent();

        _service = App.Hote.Services.GetRequiredService<ServiceVehicules>();
        Loaded += async (_, _) => await ChargerAsync();
    }

    private Vehicule? Selection =>
        (Liste.SelectedItem as VehiculeSuivi)?.Vehicule;

    private async Task ChargerAsync(int? idASelectionner = null)
    {
        TexteErreur.Text = "";

        try
        {
            _tous = await _service.ListerAvecOccupationAsync();

            Filtrer(idASelectionner);
            MettreAJourStatistiques();
        }
        catch (Exception ex)
        {
            TexteErreur.Text = "Impossible de charger la flotte : " + ex.Message;
        }
    }

    private void Filtrer(int? idASelectionner = null)
    {
        var texte = ChampRecherche.Text.Trim();

        var liste = string.IsNullOrEmpty(texte)
            ? _tous
            : _tous.Where(v =>
                    v.Vehicule.Immatriculation.Contains(texte, StringComparison.OrdinalIgnoreCase) ||
                    (v.Vehicule.TypeTransport?.Libelle ?? "").Contains(texte, StringComparison.OrdinalIgnoreCase))
                .ToList();

        Liste.ItemsSource = liste;
        TexteNombre.Text = $"{liste.Count} véhicule(s)";

        if (idASelectionner is not null)
        {
            Liste.SelectedItem = liste.FirstOrDefault(v => v.Vehicule.Id == idASelectionner);
        }

        MettreAJourBoutons();
    }

    // Chiffres de la flotte affichés en haut de la page.
    private void MettreAJourStatistiques()
    {
        TexteVehicules.Text = _tous.Count.ToString();
        TexteDisponibles.Text = _tous
            .Count(v => v.Vehicule.Statut == "Disponible").ToString();
        TexteIndisponibles.Text = _tous
            .Count(v => v.Vehicule.Statut != "Disponible").ToString();
        TexteSiegesLibres.Text = _tous.Sum(v => v.SiegesLibres).ToString();
    }

    private void Recherche_TextChanged(object sender, TextChangedEventArgs e)
    {
        Filtrer();
    }

    private void Liste_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        MettreAJourBoutons();
    }

    private void MettreAJourBoutons()
    {
        var actif = Selection is not null;
        BoutonModifier.IsEnabled = actif;
        BoutonSupprimer.IsEnabled = actif;
    }

    private async void Nouveau_Click(object sender, RoutedEventArgs e)
    {
        var fenetre = new FenetreVehicule { Owner = Window.GetWindow(this) };

        if (fenetre.ShowDialog() == true)
        {
            await ChargerAsync();
        }
    }

    private async void Modifier_Click(object sender, RoutedEventArgs e)
    {
        if (Selection is null)
        {
            return;
        }

        var id = Selection.Id;
        var fenetre = new FenetreVehicule(Selection) { Owner = Window.GetWindow(this) };

        if (fenetre.ShowDialog() == true)
        {
            await ChargerAsync(id);
        }
    }

    private async void Supprimer_Click(object sender, RoutedEventArgs e)
    {
        if (Selection is null)
        {
            return;
        }

        var vehicule = Selection;

        var reponse = MessageBox.Show(
            $"Supprimer définitivement le véhicule {vehicule.Immatriculation} ?",
            "TravelAPP",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);

        if (reponse != MessageBoxResult.Yes)
        {
            return;
        }

        try
        {
            await _service.SupprimerAsync(vehicule.Id);
            await ChargerAsync();
        }
        catch (Exception ex)
        {
            TexteErreur.Text = ex.Message;
        }
    }

    private void Liste_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (Selection is not null)
        {
            Modifier_Click(sender, e);
        }
    }
}
