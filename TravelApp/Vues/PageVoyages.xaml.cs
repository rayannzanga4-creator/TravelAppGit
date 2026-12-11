using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Extensions.DependencyInjection;
using TravelApp.App.ViewModels;
using TravelApp.Core.Services;

namespace TravelApp.App.Vues;

// La page Voyages : liste à gauche, carte à droite.
public partial class PageVoyages : UserControl
{
    private readonly VueModeleVoyages _vueModele;

    public PageVoyages()
    {
        InitializeComponent();

        var service = App.Hote.Services.GetRequiredService<ServiceVoyages>();
        _vueModele = new VueModeleVoyages(service);
        DataContext = _vueModele;

        // Quand on change de voyage, on redessine la carte.
        _vueModele.PropertyChanged += VueModele_PropertyChanged;

        Loaded += async (_, _) =>
        {
            await _vueModele.ChargerAsync();
            await AfficherCarteAsync();
        };
    }

    private async void VueModele_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(VueModeleVoyages.VoyageSelectionne))
        {
            await AfficherCarteAsync();
        }
    }

    private async Task AfficherCarteAsync()
    {
        await CarteVoyage.AfficherAsync(_vueModele.VoyageSelectionne);
    }

    private async void Nouveau_Click(object sender, RoutedEventArgs e)
    {
        var fenetre = new FenetreNouveauVoyage { Owner = Window.GetWindow(this) };

        if (fenetre.ShowDialog() == true)
        {
            await _vueModele.ChargerAsync(fenetre.VoyageCreeId);
            await AfficherCarteAsync();
        }
    }

    private async void Supprimer_Click(object sender, RoutedEventArgs e)
    {
        if (_vueModele.VoyageSelectionne is null)
        {
            MessageBox.Show(
                "Choisissez d'abord un voyage dans la liste.",
                "TravelAPP",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
            return;
        }

        var voyage = _vueModele.VoyageSelectionne;

        var reponse = MessageBox.Show(
            $"Supprimer le voyage {voyage.Reference} ({voyage.VilleDepart.Nom} → {voyage.VilleArrivee.Nom}) ?",
            "TravelAPP",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        if (reponse != MessageBoxResult.Yes)
        {
            return;
        }

        try
        {
            await _vueModele.SupprimerSelectionneAsync();
            await AfficherCarteAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "TravelAPP", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }
}
