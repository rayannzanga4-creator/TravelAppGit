using Microsoft.EntityFrameworkCore;
using TravelApp.Core.Donnees;
using TravelApp.Core.Modeles;

namespace TravelApp.Core.Services;

// Les chiffres et listes affichés sur le tableau de bord.
public class DonneesTableauDeBord
{
    public int ReservationsDuJour { get; set; }
    public decimal RecettesDuJour { get; set; }
    public int VoyagesActifs { get; set; }
    public decimal SoldesEnAttente { get; set; }

    // Détails réels utilisés pour remplir les anneaux des cartes (en %).
    public int ReservationsConfirmeesJour { get; set; }
    public decimal MontantDu { get; set; }
    public decimal MontantEncaisse { get; set; }
    public int PlacesOccupees { get; set; }
    public int PlacesTotales { get; set; }
    public int ReservationsEnCours { get; set; }
    public int ReservationsSoldees { get; set; }

    public List<Reservation> DernieresReservations { get; set; } = new();
}

// Calcule les statistiques réelles à partir de la base.
public class ServiceTableauDeBord
{
    private readonly ContexteTravel _contexte;

    public ServiceTableauDeBord(ContexteTravel contexte)
    {
        _contexte = contexte;
    }

    public async Task<DonneesTableauDeBord> ChargerAsync()
    {
        var maintenant = DateTime.Now;
        var debutJour = maintenant.Date;
        var finJour = debutJour.AddDays(1);

        var reservationsDuJour = await _contexte.Reservations
            .AsNoTracking()
            .CountAsync(r => r.DateReservation >= debutJour &&
                             r.DateReservation < finJour);

        // Réservations du jour déjà confirmées (pour l'anneau de la carte).
        var reservationsConfirmeesJour = await _contexte.Reservations
            .AsNoTracking()
            .CountAsync(r => r.DateReservation >= debutJour &&
                             r.DateReservation < finJour &&
                             r.Statut == Constantes.ReservationConfirmee);

        var paiementsDuJour = await _contexte.Paiements
            .AsNoTracking()
            .Where(p => p.DatePaiement >= debutJour && p.DatePaiement < finJour)
            .ToListAsync();

        var recettesDuJour = paiementsDuJour.Sum(p =>
            p.Type == Constantes.Remboursement ? -p.Montant : p.Montant);

        var voyagesActifsListe = await _contexte.Voyages
            .AsNoTracking()
            .Where(v => v.Statut == Constantes.VoyagePublie &&
                        v.DateDepart >= maintenant)
            .Select(v => v.PlacesTotal)
            .ToListAsync();

        var voyagesActifs = voyagesActifsListe.Count;

        // Sièges déjà pris sur ces mêmes voyages (réservations annulées exclues).
        var placesOccupees = await _contexte.Passagers
            .AsNoTracking()
            .CountAsync(p => p.Reservation.Statut != Constantes.ReservationAnnulee &&
                             p.Reservation.Voyage.Statut == Constantes.VoyagePublie &&
                             p.Reservation.Voyage.DateDepart >= maintenant);

        // Soldes restant à encaisser sur les réservations non annulées.
        var reservationsEnCours = await _contexte.Reservations
            .AsNoTracking()
            .Include(r => r.Paiements)
            .Where(r => r.Statut != Constantes.ReservationAnnulee)
            .ToListAsync();

        var soldesEnAttente = reservationsEnCours.Sum(r => r.Solde);

        // Détails réels pour les anneaux du tableau de bord.
        var montantDu = reservationsEnCours.Sum(r => r.MontantTotal);
        var montantEncaisse = reservationsEnCours.Sum(r => r.MontantPaye);
        var reservationsSoldees = reservationsEnCours.Count(r => r.Solde == 0);

        var dernieresReservations = await _contexte.Reservations
            .AsNoTracking()
            .Include(r => r.Client)
            .Include(r => r.Passagers)
            .Include(r => r.Paiements)
            .Include(r => r.Voyage).ThenInclude(v => v.VilleDepart)
            .Include(r => r.Voyage).ThenInclude(v => v.VilleArrivee)
            .OrderByDescending(r => r.DateReservation)
            .Take(5)
            .ToListAsync();

        return new DonneesTableauDeBord
        {
            ReservationsDuJour = reservationsDuJour,
            RecettesDuJour = recettesDuJour,
            VoyagesActifs = voyagesActifs,
            SoldesEnAttente = soldesEnAttente,
            ReservationsConfirmeesJour = reservationsConfirmeesJour,
            MontantDu = montantDu,
            MontantEncaisse = montantEncaisse,
            PlacesOccupees = placesOccupees,
            PlacesTotales = voyagesActifsListe.Sum(),
            ReservationsEnCours = reservationsEnCours.Count,
            ReservationsSoldees = reservationsSoldees,
            DernieresReservations = dernieresReservations,
        };
    }
}
