using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Extensions.DependencyInjection;
using TravelApp.App.Services;
using TravelApp.Core.Modeles;
using TravelApp.Core.Services;

namespace TravelApp.App.Vues;

// La page Billets : retrouver une réservation et imprimer son billet.
public partial class PageBillets : UserControl
{
    private readonly ServiceReservations _reservations;
    private readonly ServiceAdministration _administration;

    private List<Reservation> _toutes = new();

    public PageBillets()
    {
        InitializeComponent();

        _reservations = App.Hote.Services.GetRequiredService<ServiceReservations>();
        _administration = App.Hote.Services.GetRequiredService<ServiceAdministration>();

        Loaded += async (_, _) => await ChargerAsync();
    }

    private Reservation? Selection => Liste.SelectedItem as Reservation;

    private async Task ChargerAsync()
    {
        TexteErreur.Text = "";

        try
        {
            // Les réservations annulées n'ont pas de billet valable.
            var reservations = await _reservations.ListerAsync();
            _toutes = reservations
                .Where(r => r.Statut != Constantes.ReservationAnnulee)
                .ToList();

            Filtrer();
        }
        catch (Exception ex)
        {
            TexteErreur.Text = "Impossible de charger les billets : " + ex.Message;
        }
    }

    private void Filtrer()
    {
        var texte = ChampRecherche.Text.Trim();

        var liste = string.IsNullOrEmpty(texte)
            ? _toutes
            : _toutes.Where(r =>
                    r.Reference.Contains(texte, StringComparison.OrdinalIgnoreCase) ||
                    r.Client.NomComplet.Contains(texte, StringComparison.OrdinalIgnoreCase) ||
                    r.Trajet.Contains(texte, StringComparison.OrdinalIgnoreCase))
                .ToList();

        Liste.ItemsSource = liste;
        TexteNombre.Text = $"{liste.Count} billet(s)";
        BoutonBillet.IsEnabled = false;
    }

    private void Recherche_TextChanged(object sender, TextChangedEventArgs e)
    {
        Filtrer();
    }

    private void Liste_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        BoutonBillet.IsEnabled = Selection is not null;
    }

    private async void Billet_Click(object sender, RoutedEventArgs e)
    {
        if (Selection is null)
        {
            return;
        }

        await ImprimerAsync(Selection);
    }

    private void Liste_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (Selection is not null)
        {
            Billet_Click(sender, e);
        }
    }

    private async Task ImprimerAsync(Reservation reservation)
    {
        try
        {
            TexteErreur.Text = "Préparation du billet PDF…";

            var nomAgence = await _administration.NomAgenceAsync();
            var html = GenerateurDocuments.Billet(reservation, nomAgence);

            await ImpressionPdf.ImprimerAsync(html, "Billet-" + reservation.Reference);
            TexteErreur.Text = "";
        }
        catch (Exception ex)
        {
            TexteErreur.Text = "Impossible de créer le billet : " + ex.Message;
        }
    }
}
