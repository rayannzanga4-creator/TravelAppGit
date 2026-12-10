using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using Microsoft.Extensions.DependencyInjection;
using TravelApp.Core.Modeles;
using TravelApp.Core.Services;

namespace TravelApp.App.Vues;

// La page d'accueil : les chiffres réels de la base du jour.
public partial class PageTableauDeBord : UserControl
{
    private readonly ServiceTableauDeBord _service;
    private readonly ServiceReservations _reservations;

    public PageTableauDeBord()
    {
        InitializeComponent();

        _service = App.Hote.Services.GetRequiredService<ServiceTableauDeBord>();
        _reservations = App.Hote.Services.GetRequiredService<ServiceReservations>();
        Loaded += async (_, _) => await ChargerAsync();
    }

    private async Task ChargerAsync()
    {
        try
        {
            var donnees = await _service.ChargerAsync();

            TexteReservationsJour.Text = donnees.ReservationsDuJour.ToString();
            TexteRecettesJour.Text = donnees.RecettesDuJour.ToString("N0") + " FCFA";
            TexteVoyagesActifs.Text = donnees.VoyagesActifs.ToString();
            TexteSoldesEnAttente.Text = donnees.SoldesEnAttente.ToString("N0") + " FCFA";

            // Anneaux remplis avec de vrais pourcentages.
            var partConfirmees = Pourcentage(donnees.ReservationsConfirmeesJour, donnees.ReservationsDuJour);
            var partEncaissee = Pourcentage(donnees.MontantEncaisse, donnees.MontantDu);
            var partOccupee = Pourcentage(donnees.PlacesOccupees, donnees.PlacesTotales);
            var partSoldees = Pourcentage(donnees.ReservationsSoldees, donnees.ReservationsEnCours);

            DessinerAnneau(AnneauReservations, partConfirmees);
            DessinerAnneau(AnneauRecettes, partEncaissee);
            DessinerAnneau(AnneauVoyages, partOccupee);
            DessinerAnneau(AnneauSoldes, partSoldees);

            // Petite phrase sous chaque chiffre.
            TexteDetailReservations.Text = donnees.ReservationsDuJour == 0
                ? "Aucune réservation aujourd'hui"
                : $"{partConfirmees:0} % confirmées";

            TexteDetailRecettes.Text = donnees.MontantDu == 0
                ? "Aucun montant dû"
                : $"{partEncaissee:0} % du total dû encaissé";

            TexteDetailVoyages.Text = donnees.PlacesTotales == 0
                ? "Aucun siège à vendre"
                : $"{partOccupee:0} % des sièges occupés";

            TexteDetailSoldes.Text = donnees.ReservationsEnCours == 0
                ? "Aucune réservation en cours"
                : $"{partSoldees:0} % des réservations soldées";

            // Tableau des dernières réservations.
            ListeReservations.ItemsSource = donnees.DernieresReservations
                .Select(r => new LigneReservation(r))
                .ToList();
        }
        catch
        {
            // En cas d'erreur (base indisponible), on laisse les champs vides
            // plutôt que d'afficher des chiffres faux.
        }
    }

    // ---- Boutons modifier / supprimer d'une ligne du tableau ----
    private async void ModifierLigne_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.Tag is not Reservation reservation ||
            reservation.Statut == Constantes.ReservationAnnulee)
        {
            return;
        }

        var fenetre = new FenetreReservation(reservation) { Owner = Window.GetWindow(this) };

        if (fenetre.ShowDialog() == true)
        {
            await ChargerAsync();
        }
    }

    private async void SupprimerLigne_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.Tag is not Reservation reservation)
        {
            return;
        }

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
            MessageBox.Show(ex.Message, "TravelAPP", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    // Pourcentage d'une partie par rapport au total (0 si le total est vide).
    private static double Pourcentage(int partie, int total)
    {
        return total == 0 ? 0 : partie * 100.0 / total;
    }

    private static double Pourcentage(decimal partie, decimal total)
    {
        return total == 0 ? 0 : (double)(partie * 100 / total);
    }

    // Dessine la partie colorée de l'anneau : 0 % = rien, 100 % = cercle complet.
    private static void DessinerAnneau(Path chemin, double pourcentage)
    {
        var centre = new Point(36, 36);
        var rayon = 32.0;

        if (pourcentage <= 0)
        {
            chemin.Data = null;
            return;
        }

        // Presque 100 % : on dessine le cercle entier (un arc ne le ferait pas).
        if (pourcentage >= 99.9)
        {
            chemin.Data = new EllipseGeometry(centre, rayon, rayon);
            return;
        }

        // 1 % = 3,6 degrés. On part du haut du cercle et on tourne à droite.
        var angle = pourcentage * 3.6;
        var debut = new Point(36, 36 - rayon);
        var fin = new Point(
            36 + rayon * Math.Sin(angle * Math.PI / 180),
            36 - rayon * Math.Cos(angle * Math.PI / 180));

        var figure = new PathFigure { StartPoint = debut };
        figure.Segments.Add(new ArcSegment
        {
            Point = fin,
            Size = new Size(rayon, rayon),
            IsLargeArc = angle > 180,
            SweepDirection = SweepDirection.Clockwise,
        });

        chemin.Data = new PathGeometry(new[] { figure });
    }
}

// Une ligne du tableau « Dernières réservations ».
// On prépare ici les textes affichés, sans modifier le modèle Reservation.
public class LigneReservation
{
    public LigneReservation(Reservation reservation)
    {
        Reservation = reservation;

        Client = reservation.Client.NomComplet;

        // Initiales : première lettre des deux premiers mots du nom.
        var mots = Client.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        Initiales = string.Concat(mots.Take(2).Select(m => m[0])).ToUpper();

        Trajet = reservation.Trajet;
        Date = reservation.DateReservation.ToString("dd/MM/yyyy");

        // Numéros de siège réservés (la réservation peut avoir plusieurs passagers).
        var places = reservation.Passagers
            .OrderBy(p => p.NumeroPlace)
            .Select(p => p.NumeroPlace)
            .ToList();

        Sieges = places.Count == 0 ? "—" : "Siège " + string.Join(", ", places);

        if (reservation.Statut == Constantes.ReservationAnnulee)
        {
            StatutPaiement = "Annulée";
        }
        else if (reservation.Solde == 0)
        {
            StatutPaiement = "Payé";
        }
        else if (reservation.MontantPaye > 0)
        {
            StatutPaiement = "Partiel";
        }
        else
        {
            StatutPaiement = "En attente";
        }
    }

    public Reservation Reservation { get; }
    public string Client { get; }
    public string Initiales { get; }
    public string Trajet { get; }
    public string Date { get; }
    public string Sieges { get; }
    public string StatutPaiement { get; }
}
