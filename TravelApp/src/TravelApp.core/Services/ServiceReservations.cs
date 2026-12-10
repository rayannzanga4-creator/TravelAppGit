using Microsoft.EntityFrameworkCore;
using TravelApp.Core.Donnees;
using TravelApp.Core.Modeles;

namespace TravelApp.Core.Services;

// Un voyage publié avec le nombre de places encore libres.
public class VoyageDisponible
{
    public Voyage Voyage { get; set; } = null!;
    public int PlacesRestantes { get; set; }

    public string Description =>
        $"{Voyage.VilleDepart.Nom} → {Voyage.VilleArrivee.Nom} — " +
        $"{Voyage.DateDepart:dd/MM/yyyy HH:mm} — {PlacesRestantes} place(s)";
}

// Un passager saisi dans la fenêtre de réservation (pas encore enregistré).
// Les propriétés sont modifiables pour être liées aux champs de la fenêtre.
public class PassagerSaisi
{
    public string Nom { get; set; } = "";
    public string Prenom { get; set; } = "";
    public string? Telephone { get; set; }
}

// Toutes les opérations sur les réservations et leurs passagers.
public class ServiceReservations
{
    private readonly ContexteTravel _contexte;
    private readonly ServiceJournal _journal;

    public ServiceReservations(ContexteTravel contexte, ServiceJournal journal)
    {
        _contexte = contexte;
        _journal = journal;
    }

    // Voyages publiés à venir, avec les places restantes.
    // On peut demander à inclure le voyage d'une réservation en cours de
    // modification, même s'il n'est plus proposé (voyage complet par exemple).
    public async Task<List<VoyageDisponible>> ListerVoyagesDisponiblesAsync(int? voyageAInclure = null)
    {
        var maintenant = DateTime.Now;

        var voyages = await _contexte.Voyages
            .AsNoTracking()
            .Include(v => v.VilleDepart)
            .Include(v => v.VilleArrivee)
            .Where(v => v.Statut == Constantes.VoyagePublie && v.DateDepart >= maintenant)
            .OrderBy(v => v.DateDepart)
            .ToListAsync();

        var ids = voyages.Select(v => v.Id).ToList();

        // Nombre de passagers déjà inscrits sur chaque voyage
        // (les réservations annulées ne comptent pas).
        var compteurs = await _contexte.Passagers
            .AsNoTracking()
            .Where(p => ids.Contains(p.Reservation.VoyageId) &&
                        p.Reservation.Statut != Constantes.ReservationAnnulee)
            .GroupBy(p => p.Reservation.VoyageId)
            .Select(g => new { VoyageId = g.Key, Nombre = g.Count() })
            .ToListAsync();

        var liste = voyages
            .Select(v =>
            {
                var pris = compteurs.FirstOrDefault(o => o.VoyageId == v.Id)?.Nombre ?? 0;
                return new VoyageDisponible
                {
                    Voyage = v,
                    PlacesRestantes = v.PlacesTotal - pris,
                };
            })
            .Where(v => v.PlacesRestantes > 0)
            .ToList();

        if (voyageAInclure is not null && liste.All(v => v.Voyage.Id != voyageAInclure))
        {
            var voyage = await _contexte.Voyages
                .AsNoTracking()
                .Include(v => v.VilleDepart)
                .Include(v => v.VilleArrivee)
                .FirstOrDefaultAsync(v => v.Id == voyageAInclure);

            if (voyage is not null)
            {
                var pris = await _contexte.Passagers
                    .AsNoTracking()
                    .CountAsync(p => p.Reservation.VoyageId == voyage.Id &&
                                     p.Reservation.Statut != Constantes.ReservationAnnulee);

                liste.Add(new VoyageDisponible
                {
                    Voyage = voyage,
                    PlacesRestantes = Math.Max(0, voyage.PlacesTotal - pris),
                });

                liste = liste.OrderBy(v => v.Voyage.DateDepart).ToList();
            }
        }

        return liste;
    }

    public Task<List<Reservation>> ListerAsync()
    {
        return _contexte.Reservations
            .AsNoTracking()
            .Include(r => r.Client)
            .Include(r => r.Voyage).ThenInclude(v => v.VilleDepart)
            .Include(r => r.Voyage).ThenInclude(v => v.VilleArrivee)
            .Include(r => r.Passagers)
            .Include(r => r.Paiements)
            .OrderByDescending(r => r.DateReservation)
            .ToListAsync();
    }

    public Task<Reservation?> ObtenirAsync(int id)
    {
        return _contexte.Reservations
            .AsNoTracking()
            .Include(r => r.Client)
            .Include(r => r.Voyage).ThenInclude(v => v.VilleDepart)
            .Include(r => r.Voyage).ThenInclude(v => v.VilleArrivee)
            .Include(r => r.Passagers)
            .Include(r => r.Paiements)
            .FirstOrDefaultAsync(r => r.Id == id);
    }

    public async Task<Reservation> CreerAsync(
        int voyageId,
        int clientId,
        IReadOnlyList<PassagerSaisi> passagers)
    {
        VerifierPassagers(passagers);

        var voyage = await _contexte.Voyages
            .AsNoTracking()
            .FirstOrDefaultAsync(v => v.Id == voyageId)
            ?? throw new InvalidOperationException("Voyage introuvable.");

        if (voyage.Statut != Constantes.VoyagePublie)
        {
            throw new InvalidOperationException("Ce voyage n'est pas publié.");
        }

        if (voyage.DateDepart < DateTime.Now)
        {
            throw new InvalidOperationException("Ce voyage est déjà parti.");
        }

        var client = await _contexte.Clients
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == clientId)
            ?? throw new InvalidOperationException("Client introuvable.");

        if (!client.Actif)
        {
            throw new InvalidOperationException("Ce client est désactivé.");
        }

        // Places déjà prises sur ce voyage.
        var utilisees = await _contexte.Passagers
            .AsNoTracking()
            .Where(p => p.Reservation.VoyageId == voyageId &&
                        p.Reservation.Statut != Constantes.ReservationAnnulee)
            .Select(p => p.NumeroPlace)
            .ToListAsync();

        // On attribue automatiquement les premières places libres.
        var placesLibres = Enumerable
            .Range(1, voyage.PlacesTotal)
            .Except(utilisees)
            .Take(passagers.Count)
            .ToList();

        if (placesLibres.Count < passagers.Count)
        {
            throw new InvalidOperationException(
                $"Il ne reste que {placesLibres.Count} place(s) sur ce voyage.");
        }

        var reservation = new Reservation
        {
            Reference = await CreerReferenceAsync(),
            ClientId = clientId,
            VoyageId = voyageId,
            DateReservation = DateTime.Now,
            Statut = Constantes.ReservationEnAttente,
            MontantTotal = voyage.Tarif * passagers.Count,
        };

        for (var i = 0; i < passagers.Count; i++)
        {
            var telephone = passagers[i].Telephone;

            reservation.Passagers.Add(new Passager
            {
                Nom = passagers[i].Nom.Trim(),
                Prenom = passagers[i].Prenom.Trim(),
                Telephone = string.IsNullOrWhiteSpace(telephone)
                    ? null
                    : telephone.Trim(),
                NumeroPlace = placesLibres[i],
            });
        }

        _contexte.Reservations.Add(reservation);
        await _contexte.SaveChangesAsync();

        await _journal.EnregistrerAsync(
            "Création réservation",
            "Reservation",
            reservation.Id,
            $"{reservation.Reference} — {client.NomComplet} — {passagers.Count} passager(s)");

        return reservation;
    }

    // Modifie une réservation existante (voyage, client et passagers).
    // Les places sont réattribuées automatiquement.
    public async Task<Reservation> ModifierAsync(
        int id,
        int voyageId,
        int clientId,
        IReadOnlyList<PassagerSaisi> passagers)
    {
        VerifierPassagers(passagers);

        _contexte.ChangeTracker.Clear();

        var reservation = await _contexte.Reservations
            .Include(r => r.Passagers)
            .Include(r => r.Paiements)
            .FirstOrDefaultAsync(r => r.Id == id)
            ?? throw new InvalidOperationException("Réservation introuvable.");

        if (reservation.Statut == Constantes.ReservationAnnulee)
        {
            throw new InvalidOperationException(
                "Une réservation annulée ne peut pas être modifiée.");
        }

        var voyage = await _contexte.Voyages
            .AsNoTracking()
            .FirstOrDefaultAsync(v => v.Id == voyageId)
            ?? throw new InvalidOperationException("Voyage introuvable.");

        if (voyage.Statut != Constantes.VoyagePublie)
        {
            throw new InvalidOperationException("Ce voyage n'est pas publié.");
        }

        if (voyage.DateDepart < DateTime.Now)
        {
            throw new InvalidOperationException("Ce voyage est déjà parti.");
        }

        var client = await _contexte.Clients
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == clientId)
            ?? throw new InvalidOperationException("Client introuvable.");

        if (!client.Actif)
        {
            throw new InvalidOperationException("Ce client est désactivé.");
        }

        var nouveauTotal = voyage.Tarif * passagers.Count;

        if (reservation.MontantPaye > nouveauTotal)
        {
            throw new InvalidOperationException(
                $"Impossible : {reservation.MontantPaye:N0} FCFA sont déjà payés. " +
                "Remboursez la différence avant de réduire la réservation.");
        }

        // Places prises par les AUTRES réservations sur ce voyage.
        var utilisees = await _contexte.Passagers
            .AsNoTracking()
            .Where(p => p.Reservation.VoyageId == voyageId &&
                        p.Reservation.Statut != Constantes.ReservationAnnulee &&
                        p.ReservationId != id)
            .Select(p => p.NumeroPlace)
            .ToListAsync();

        var placesLibres = Enumerable
            .Range(1, voyage.PlacesTotal)
            .Except(utilisees)
            .Take(passagers.Count)
            .ToList();

        if (placesLibres.Count < passagers.Count)
        {
            throw new InvalidOperationException(
                $"Il ne reste que {placesLibres.Count} place(s) sur ce voyage.");
        }

        // On remplace les anciens passagers par les nouveaux.
        _contexte.Passagers.RemoveRange(reservation.Passagers);
        reservation.Passagers.Clear();

        for (var i = 0; i < passagers.Count; i++)
        {
            var telephone = passagers[i].Telephone;

            reservation.Passagers.Add(new Passager
            {
                Nom = passagers[i].Nom.Trim(),
                Prenom = passagers[i].Prenom.Trim(),
                Telephone = string.IsNullOrWhiteSpace(telephone)
                    ? null
                    : telephone.Trim(),
                NumeroPlace = placesLibres[i],
            });
        }

        reservation.VoyageId = voyageId;
        reservation.ClientId = clientId;
        reservation.MontantTotal = nouveauTotal;

        await _contexte.SaveChangesAsync();

        await _journal.EnregistrerAsync(
            "Modification réservation",
            "Reservation",
            id,
            $"{reservation.Reference} — {client.NomComplet} — {passagers.Count} passager(s)");

        return reservation;
    }

    // Supprime une réservation qui n'a encore ni paiement ni facture.
    // Sinon, il faut l'annuler pour conserver l'historique comptable.
    public async Task SupprimerAsync(int id)
    {
        _contexte.ChangeTracker.Clear();

        var reservation = await _contexte.Reservations
            .Include(r => r.Paiements)
            .FirstOrDefaultAsync(r => r.Id == id)
            ?? throw new InvalidOperationException("Réservation introuvable.");

        if (reservation.Paiements.Count > 0)
        {
            throw new InvalidOperationException(
                "Impossible de supprimer : des paiements sont enregistrés. " +
                "Annulez plutôt la réservation pour garder l'historique.");
        }

        if (await _contexte.Factures.AnyAsync(f => f.ReservationId == id))
        {
            throw new InvalidOperationException(
                "Impossible de supprimer : une facture est liée à cette réservation. " +
                "Annulez plutôt la réservation.");
        }

        _contexte.Reservations.Remove(reservation);
        await _contexte.SaveChangesAsync();

        await _journal.EnregistrerAsync(
            "Suppression réservation", "Reservation", id, reservation.Reference);
    }

    public async Task ConfirmerAsync(int id)
    {
        _contexte.ChangeTracker.Clear();
        var reservation = await _contexte.Reservations.FindAsync(id)
            ?? throw new InvalidOperationException("Réservation introuvable.");

        if (reservation.Statut == Constantes.ReservationAnnulee)
        {
            throw new InvalidOperationException("Cette réservation est annulée.");
        }

        reservation.Statut = Constantes.ReservationConfirmee;
        await _contexte.SaveChangesAsync();

        await _journal.EnregistrerAsync(
            "Confirmation réservation", "Reservation", id, reservation.Reference);
    }

    public async Task AnnulerAsync(int id, string motif)
    {
        _contexte.ChangeTracker.Clear();
        var reservation = await _contexte.Reservations.FindAsync(id)
            ?? throw new InvalidOperationException("Réservation introuvable.");

        if (reservation.Statut == Constantes.ReservationAnnulee)
        {
            throw new InvalidOperationException("Cette réservation est déjà annulée.");
        }

        reservation.Statut = Constantes.ReservationAnnulee;
        reservation.DateAnnulation = DateTime.Now;
        reservation.MotifAnnulation = string.IsNullOrWhiteSpace(motif)
            ? "Non précisé"
            : motif.Trim();

        await _contexte.SaveChangesAsync();

        await _journal.EnregistrerAsync(
            "Annulation réservation", "Reservation", id,
            $"{reservation.Reference} — {reservation.MotifAnnulation}");
    }

    // Vérifie qu'il y a au moins un passager, avec nom et prénom.
    private static void VerifierPassagers(IReadOnlyList<PassagerSaisi> passagers)
    {
        if (passagers.Count == 0)
        {
            throw new InvalidOperationException("Ajoutez au moins un passager.");
        }

        foreach (var passager in passagers)
        {
            if (string.IsNullOrWhiteSpace(passager.Nom) ||
                string.IsNullOrWhiteSpace(passager.Prenom))
            {
                throw new InvalidOperationException(
                    "Le nom et le prénom de chaque passager sont obligatoires.");
            }
        }
    }

    // Référence lisible du type RES-2026-0001.
    // On repart du plus grand numéro existant pour éviter les doublons
    // après la suppression d'une réservation.
    private async Task<string> CreerReferenceAsync()
    {
        var prefixe = $"RES-{DateTime.Now:yyyy}-";

        var derniere = await _contexte.Reservations
            .Where(r => r.Reference.StartsWith(prefixe))
            .OrderByDescending(r => r.Reference)
            .Select(r => r.Reference)
            .FirstOrDefaultAsync();

        var numero = 1;

        if (derniere is not null &&
            int.TryParse(derniere[prefixe.Length..], out var dernierNumero))
        {
            numero = dernierNumero + 1;
        }

        return prefixe + numero.ToString("0000");
    }
}
