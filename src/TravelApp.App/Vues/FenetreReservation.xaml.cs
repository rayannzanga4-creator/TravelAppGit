using System.Collections.ObjectModel;
using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using TravelApp.Core.Modeles;
using TravelApp.Core.Services;

namespace TravelApp.App.Vues;

// Fenêtre pour créer une réservation avec un ou plusieurs passagers.
public partial class FenetreReservation : Window
{
    private readonly ServiceReservations _reservations;
    private readonly ServiceClients _clients;

    // Null à la création, rempli quand on modifie une réservation existante.
    private readonly Reservation? _reservation;

    private readonly ObservableCollection<PassagerSaisi> _passagers = new();

    public Reservation? ReservationCreee { get; private set; }

    public FenetreReservation(Reservation? reservation = null)
    {
        InitializeComponent();

        _reservations = App.Hote.Services.GetRequiredService<ServiceReservations>();
        _clients = App.Hote.Services.GetRequiredService<ServiceClients>();
        _reservation = reservation;

        ListePassagers.ItemsSource = _passagers;

        if (reservation is null)
        {
            _passagers.Add(new PassagerSaisi());
        }
        else
        {
            Title = "Modifier la réservation";
            TitreFenetre.Text = "Modifier la réservation";
            BoutonCreer.Content = "Enregistrer les modifications";

            foreach (var passager in reservation.Passagers.OrderBy(p => p.Id))
            {
                _passagers.Add(new PassagerSaisi
                {
                    Nom = passager.Nom,
                    Prenom = passager.Prenom,
                    Telephone = passager.Telephone,
                });
            }

            if (_passagers.Count == 0)
            {
                _passagers.Add(new PassagerSaisi());
            }
        }

        Loaded += async (_, _) => await ChargerAsync();
    }

    private VoyageDisponible? VoyageSelectionne => ComboVoyage.SelectedItem as VoyageDisponible;

    private Client? ClientSelectionne => ComboClient.SelectedItem as Client;

    private async Task ChargerAsync(int? clientASelectionner = null)
    {
        try
        {
            var voyages = await _reservations.ListerVoyagesDisponiblesAsync(_reservation?.VoyageId);
            ComboVoyage.ItemsSource = voyages;

            if (voyages.Count == 0)
            {
                TexteErreur.Text = "Aucun voyage publié avec des places libres pour le moment.";
            }
            else
            {
                if (_reservation is not null)
                {
                    ComboVoyage.SelectedItem =
                        voyages.FirstOrDefault(v => v.Voyage.Id == _reservation.VoyageId);
                }

                if (ComboVoyage.SelectedItem is null)
                {
                    ComboVoyage.SelectedIndex = 0;
                }
            }

            var clients = await _clients.ListerActifsAsync();
            ComboClient.ItemsSource = clients;

            if (clientASelectionner is not null)
            {
                ComboClient.SelectedItem = clients.FirstOrDefault(c => c.Id == clientASelectionner);
            }
            else if (_reservation is not null)
            {
                ComboClient.SelectedItem =
                    clients.FirstOrDefault(c => c.Id == _reservation.ClientId);
            }

            if (ComboClient.SelectedItem is null && clients.Count > 0)
            {
                ComboClient.SelectedIndex = 0;
            }

            MettreAJourTotal();
        }
        catch (Exception ex)
        {
            TexteErreur.Text = "Impossible de charger les voyages : " + ex.Message;
        }
    }

    private void Choix_Changed(object sender, RoutedEventArgs e)
    {
        MettreAJourTotal();
    }

    private void MettreAJourTotal()
    {
        var voyage = VoyageSelectionne;
        var total = (voyage?.Voyage.Tarif ?? 0) * _passagers.Count;

        TexteTotal.Text = total.ToString("N0") + " FCFA";
    }

    private void AjouterPassager_Click(object sender, RoutedEventArgs e)
    {
        _passagers.Add(new PassagerSaisi());
        MettreAJourTotal();
    }

    private void RetirerPassager_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement bouton ||
            bouton.Tag is not PassagerSaisi passager)
        {
            return;
        }

        if (_passagers.Count <= 1)
        {
            TexteErreur.Text = "Une réservation doit contenir au moins un passager.";
            return;
        }

        _passagers.Remove(passager);
        MettreAJourTotal();
    }

    private async void NouveauClient_Click(object sender, RoutedEventArgs e)
    {
        var fenetre = new FenetreClient { Owner = this };

        if (fenetre.ShowDialog() == true && fenetre.ClientEnregistre is not null)
        {
            var client = fenetre.ClientEnregistre;

            // On propose ce nouveau client comme premier passager.
            var premier = _passagers[0];

            if (string.IsNullOrWhiteSpace(premier.Nom) &&
                string.IsNullOrWhiteSpace(premier.Prenom))
            {
                premier.Nom = client.Nom;
                premier.Prenom = client.Prenom;
                premier.Telephone = client.Telephone;

                // On force la réaffichage des champs liés.
                ListePassagers.Items.Refresh();
            }

            await ChargerAsync(client.Id);
        }
    }

    private async void Creer_Click(object sender, RoutedEventArgs e)
    {
        TexteErreur.Text = "";

        if (VoyageSelectionne is null)
        {
            TexteErreur.Text = "Choisissez un voyage.";
            return;
        }

        if (ClientSelectionne is null)
        {
            TexteErreur.Text = "Choisissez un client.";
            return;
        }

        BoutonCreer.IsEnabled = false;

        try
        {
            if (_reservation is null)
            {
                ReservationCreee = await _reservations.CreerAsync(
                    VoyageSelectionne.Voyage.Id,
                    ClientSelectionne.Id,
                    _passagers.ToList());
            }
            else
            {
                ReservationCreee = await _reservations.ModifierAsync(
                    _reservation.Id,
                    VoyageSelectionne.Voyage.Id,
                    ClientSelectionne.Id,
                    _passagers.ToList());
            }

            DialogResult = true;
        }
        catch (Exception ex)
        {
            TexteErreur.Text = ex.Message;
        }
        finally
        {
            BoutonCreer.IsEnabled = true;
        }
    }

    private void Annuler_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }
}
