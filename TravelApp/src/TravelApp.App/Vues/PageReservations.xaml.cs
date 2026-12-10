using System.Windows;
using System.Windows.Controls;
using Microsoft.Extensions.DependencyInjection;
using TravelApp.App.Services;
using TravelApp.Core.Modeles;
using TravelApp.Core.Services;

namespace TravelApp.App.Vues;

// La page Réservations : création, confirmation, annulation et billets PDF.
public partial class PageReservations : UserControl
{
    private readonly ServiceReservations _reservations;
    private readonly ServiceAdministration _administration;
    private readonly string _rechercheInitiale;

    private List<Reservation> _toutes = new();

    public PageReservations(string rechercheInitiale = "")
    {
        InitializeComponent();

        _reservations = App.Hote.Services.GetRequiredService<ServiceReservations>();
        _administration = App.Hote.Services.GetRequiredService<ServiceAdministration>();
        _rechercheInitiale = rechercheInitiale;

        Loaded += async (_, _) => await ChargerAsync();
    }

    private Reservation? Selection => Liste.SelectedItem as Reservation;

    private async Task ChargerAsync(int? idASelectionner = null)
    {
        TexteErreur.Text = "";

        try
        {
            _toutes = await _reservations.ListerAsync();
            Filtrer(idASelectionner);

            // Recherche lancée depuis la barre du haut (touche Entrée).
            if (_rechercheInitiale.Length > 0)
            {
                ChampRecherche.Text = _rechercheInitiale;
            }
        }
        catch (Exception ex)
        {
            TexteErreur.Text = "Impossible de charger les réservations : " + ex.Message;
        }
    }

    private void Filtrer(int? idASelectionner = null)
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
        TexteNombre.Text = $"{liste.Count} réservation(s)";

        if (idASelectionner is not null)
        {
            Liste.SelectedItem = liste.FirstOrDefault(r => r.Id == idASelectionner);
        }

        MettreAJourBoutons();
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
        var reservation = Selection;

        BoutonModifier.IsEnabled =
            reservation is not null &&
            reservation.Statut != Constantes.ReservationAnnulee;

        BoutonSupprimer.IsEnabled = reservation is not null;

        BoutonConfirmer.IsEnabled =
            reservation is { Statut: Constantes.ReservationEnAttente };

        BoutonAnnuler.IsEnabled =
            reservation is not null &&
            reservation.Statut != Constantes.ReservationAnnulee;

        BoutonBillet.IsEnabled = reservation is not null;
    }

    private async void Nouvelle_Click(object sender, RoutedEventArgs e)
    {
        var fenetre = new FenetreReservation { Owner = Window.GetWindow(this) };

        if (fenetre.ShowDialog() != true)
        {
            return;
        }

        await ChargerAsync(fenetre.ReservationCreee?.Id);

        if (fenetre.ReservationCreee is not null)
        {
            var reponse = MessageBox.Show(
                $"Réservation {fenetre.ReservationCreee.Reference} créée.\n" +
                "Voulez-vous imprimer le billet maintenant ?",
                "TravelAPP",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (reponse == MessageBoxResult.Yes)
            {
                await ImprimerBilletAsync(fenetre.ReservationCreee);
            }
        }
    }

    private async void Modifier_Click(object sender, RoutedEventArgs e)
    {
        if (Selection is null || Selection.Statut == Constantes.ReservationAnnulee)
        {
            return;
        }

        var reservation = Selection;
        var fenetre = new FenetreReservation(reservation) { Owner = Window.GetWindow(this) };

        if (fenetre.ShowDialog() == true)
        {
            await ChargerAsync(reservation.Id);
        }
    }

    private async void Supprimer_Click(object sender, RoutedEventArgs e)
    {
        if (Selection is null)
        {
            return;
        }

        var reservation = Selection;

        var reponse = MessageBox.Show(
            $"Supprimer définitivement la réservation {reservation.Reference} ?\n" +
            "Les places seront libérées sur le voyage.",
            "TravelAPP",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);

        if (reponse != MessageBoxResult.Yes)
        {
            return;
        }

        try
        {
            await _reservations.SupprimerAsync(reservation.Id);
            await ChargerAsync();
        }
        catch (Exception ex)
        {
            TexteErreur.Text = ex.Message;
        }
    }

    private async void Confirmer_Click(object sender, RoutedEventArgs e)
    {
        if (Selection is null)
        {
            return;
        }

        var reservation = Selection;

        var reponse = MessageBox.Show(
            $"Confirmer la réservation {reservation.Reference} ?",
            "TravelAPP",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        if (reponse != MessageBoxResult.Yes)
        {
            return;
        }

        try
        {
            await _reservations.ConfirmerAsync(reservation.Id);
            await ChargerAsync(reservation.Id);
        }
        catch (Exception ex)
        {
            TexteErreur.Text = ex.Message;
        }
    }

    private async void AnnulerReservation_Click(object sender, RoutedEventArgs e)
    {
        if (Selection is null)
        {
            return;
        }

        var reservation = Selection;

        var fenetre = new FenetreMotifAnnulation(reservation.Reference)
        {
            Owner = Window.GetWindow(this),
        };

        if (fenetre.ShowDialog() != true)
        {
            return;
        }

        try
        {
            await _reservations.AnnulerAsync(reservation.Id, fenetre.Motif);
            await ChargerAsync(reservation.Id);
        }
        catch (Exception ex)
        {
            TexteErreur.Text = ex.Message;
        }
    }

    private async void Billet_Click(object sender, RoutedEventArgs e)
    {
        if (Selection is not null)
        {
            await ImprimerBilletAsync(Selection);
        }
    }

    private async Task ImprimerBilletAsync(Reservation reservation)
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
