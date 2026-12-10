using System.Windows;
using System.Windows.Controls;
using Microsoft.Extensions.DependencyInjection;
using TravelApp.App.Services;
using TravelApp.Core.Modeles;
using TravelApp.Core.Services;

namespace TravelApp.App.Vues;

// La page Paiements : encaissements, remboursements, factures et reçus.
public partial class PagePaiements : UserControl
{
    private readonly ServicePaiements _service;
    private readonly ServiceAdministration _administration;

    private List<Reservation> _reservations = new();

    public PagePaiements()
    {
        InitializeComponent();

        _service = App.Hote.Services.GetRequiredService<ServicePaiements>();
        _administration = App.Hote.Services.GetRequiredService<ServiceAdministration>();

        Loaded += async (_, _) => await ChargerAsync();
    }

    private Reservation? ReservationSelectionnee => ListeReservations.SelectedItem as Reservation;

    private Paiement? PaiementSelectionne => ListePaiements.SelectedItem as Paiement;

    private async Task ChargerAsync(int? idReservation = null, int? idPaiement = null)
    {
        TexteErreur.Text = "";

        try
        {
            _reservations = await _service.ListerReservationsAsync();
            var paiements = await _service.ListerPaiementsAsync();

            FiltrerReservations();

            ListePaiements.ItemsSource = paiements;

            if (idPaiement is not null)
            {
                ListePaiements.SelectedItem = paiements.FirstOrDefault(p => p.Id == idPaiement);
            }

            if (idReservation is not null)
            {
                ListeReservations.SelectedItem = ListeReservations.Items
                    .OfType<Reservation>()
                    .FirstOrDefault(r => r.Id == idReservation);
            }

            await ChargerSyntheseAsync();
        }
        catch (Exception ex)
        {
            TexteErreur.Text = "Impossible de charger les paiements : " + ex.Message;
        }
    }

    private void FiltrerReservations()
    {
        var texte = ChampRecherche.Text.Trim();

        var liste = string.IsNullOrEmpty(texte)
            ? _reservations
            : _reservations.Where(r =>
                    r.Reference.Contains(texte, StringComparison.OrdinalIgnoreCase) ||
                    r.Client.NomComplet.Contains(texte, StringComparison.OrdinalIgnoreCase) ||
                    r.Trajet.Contains(texte, StringComparison.OrdinalIgnoreCase))
                .ToList();

        ListeReservations.ItemsSource = liste;
        MettreAJourBoutons();
    }

    private async Task ChargerSyntheseAsync()
    {
        var aujourdHui = DateTime.Today;
        var synthese = await _service.CalculerSyntheseAsync(aujourdHui, aujourdHui);

        TexteRecettesJour.Text = synthese.Recettes.ToString("N0") + " FCFA";
        TexteDepensesJour.Text = synthese.Depenses.ToString("N0") + " FCFA";
        TexteSoldeJour.Text = synthese.Solde.ToString("N0") + " FCFA";
    }

    private void Recherche_TextChanged(object sender, TextChangedEventArgs e)
    {
        FiltrerReservations();
    }

    private void Reservations_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        MettreAJourBoutons();
    }

    private void Paiements_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        MettreAJourBoutons();
    }

    private void MettreAJourBoutons()
    {
        var reservation = ReservationSelectionnee;
        var utilisable = reservation is not null &&
                         reservation.Statut != Constantes.ReservationAnnulee;

        BoutonPayer.IsEnabled = utilisable;
        BoutonFacture.IsEnabled = utilisable;
        BoutonRecu.IsEnabled = PaiementSelectionne is not null;
    }

    private async void Payer_Click(object sender, RoutedEventArgs e)
    {
        if (ReservationSelectionnee is null)
        {
            return;
        }

        var reservation = ReservationSelectionnee;
        var fenetre = new FenetrePaiement(reservation) { Owner = Window.GetWindow(this) };

        if (fenetre.ShowDialog() != true || fenetre.PaiementEnregistre is null)
        {
            return;
        }

        await ChargerAsync(reservation.Id, fenetre.PaiementEnregistre.Id);

        var reponse = MessageBox.Show(
            $"Opération enregistrée ({fenetre.PaiementEnregistre.Montant:N0} FCFA).\n" +
            "Voulez-vous imprimer le reçu ?",
            "TravelAPP",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        if (reponse == MessageBoxResult.Yes)
        {
            await ImprimerRecuAsync(fenetre.PaiementEnregistre.Id);
        }
    }

    private async void Facture_Click(object sender, RoutedEventArgs e)
    {
        if (ReservationSelectionnee is null)
        {
            return;
        }

        try
        {
            TexteErreur.Text = "Préparation de la facture PDF…";

            var facture = await _service.CreerFactureAsync(ReservationSelectionnee.Id);
            var complete = await _service.ObtenirFactureAsync(facture.Id);

            if (complete is null)
            {
                TexteErreur.Text = "Facture introuvable.";
                return;
            }

            var nomAgence = await _administration.NomAgenceAsync();
            var html = GenerateurDocuments.Facture(complete, nomAgence);

            await ImpressionPdf.ImprimerAsync(html, "Facture-" + complete.Numero);
            TexteErreur.Text = "";
        }
        catch (Exception ex)
        {
            TexteErreur.Text = "Impossible de créer la facture : " + ex.Message;
        }
    }

    private async void Recu_Click(object sender, RoutedEventArgs e)
    {
        if (PaiementSelectionne is not null)
        {
            await ImprimerRecuAsync(PaiementSelectionne.Id);
        }
    }

    private async Task ImprimerRecuAsync(int paiementId)
    {
        try
        {
            TexteErreur.Text = "Préparation du reçu PDF…";

            var recus = await _service.ListerRecusAsync();
            var recu = recus.FirstOrDefault(r => r.PaiementId == paiementId);

            if (recu is null)
            {
                TexteErreur.Text = "Aucun reçu trouvé pour cette opération.";
                return;
            }

            var complet = await _service.ObtenirRecuAsync(recu.Id);

            if (complet is null)
            {
                TexteErreur.Text = "Reçu introuvable.";
                return;
            }

            var nomAgence = await _administration.NomAgenceAsync();
            var html = GenerateurDocuments.RecuDocument(complet, nomAgence);

            await ImpressionPdf.ImprimerAsync(html, "Recu-" + complet.Numero);
            TexteErreur.Text = "";
        }
        catch (Exception ex)
        {
            TexteErreur.Text = "Impossible de créer le reçu : " + ex.Message;
        }
    }
}
