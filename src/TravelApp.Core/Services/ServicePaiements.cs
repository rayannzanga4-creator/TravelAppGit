using Microsoft.EntityFrameworkCore;
using TravelApp.Core.Donnees;
using TravelApp.Core.Modeles;

namespace TravelApp.Core.Services;

// Résultat d'un rapport financier sur une période.
public record SyntheseFinanciere(
    decimal Recettes,
    decimal Depenses,
    decimal Solde,
    int NombrePaiements,
    int NombreReservations);

// Toutes les opérations d'argent : paiements, factures, reçus et dépenses.
public class ServicePaiements
{
    private readonly ContexteTravel _contexte;
    private readonly ServiceJournal _journal;
    private readonly SessionUtilisateur _session;

    public ServicePaiements(
        ContexteTravel contexte,
        ServiceJournal journal,
        SessionUtilisateur session)
    {
        _contexte = contexte;
        _journal = journal;
        _session = session;
    }

    // ---------------- PAIEMENTS ----------------

    public Task<List<Reservation>> ListerReservationsAsync()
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

    public Task<List<Paiement>> ListerPaiementsAsync(int maximum = 300)
    {
        return _contexte.Paiements
            .AsNoTracking()
            .Include(p => p.Reservation).ThenInclude(r => r.Client)
            .Include(p => p.Reservation).ThenInclude(r => r.Voyage)
            .OrderByDescending(p => p.DatePaiement)
            .Take(maximum)
            .ToListAsync();
    }

    // Enregistre un encaissement ou un remboursement et crée son reçu.
    public async Task<Paiement> EnregistrerAsync(
        int reservationId,
        decimal montant,
        string modePaiement,
        string type,
        string? reference)
    {
        if (montant <= 0)
        {
            throw new InvalidOperationException("Le montant doit être supérieur à zéro.");
        }

        if (type != Constantes.Paiement && type != Constantes.Remboursement)
        {
            throw new InvalidOperationException("Type d'opération invalide.");
        }

        _contexte.ChangeTracker.Clear();

        var reservation = await _contexte.Reservations
            .AsNoTracking()
            .Include(r => r.Paiements)
            .FirstOrDefaultAsync(r => r.Id == reservationId)
            ?? throw new InvalidOperationException("Réservation introuvable.");

        if (type == Constantes.Paiement)
        {
            if (reservation.Statut == Constantes.ReservationAnnulee)
            {
                throw new InvalidOperationException(
                    "Impossible d'encaisser un paiement sur une réservation annulée.");
            }

            if (montant > reservation.Solde)
            {
                throw new InvalidOperationException(
                    $"Le montant dépasse le solde restant ({reservation.Solde:N0} FCFA).");
            }
        }
        else if (montant > reservation.MontantPaye)
        {
            throw new InvalidOperationException(
                $"Le remboursement dépasse le montant déjà payé ({reservation.MontantPaye:N0} FCFA).");
        }

        var paiement = new Paiement
        {
            ReservationId = reservationId,
            DatePaiement = DateTime.Now,
            Montant = montant,
            ModePaiement = string.IsNullOrWhiteSpace(modePaiement) ? "Espèces" : modePaiement.Trim(),
            Type = type,
            Reference = string.IsNullOrWhiteSpace(reference) ? null : reference.Trim(),
            EnregistreParId = _session.UtilisateurId,
        };

        _contexte.Paiements.Add(paiement);
        await _contexte.SaveChangesAsync();

        // Un reçu est créé automatiquement après chaque opération.
        var recu = new Recu
        {
            PaiementId = paiement.Id,
            Numero = await CreerNumeroRecuAsync(),
            DateEmission = DateTime.Now,
            Montant = montant,
        };

        _contexte.Recus.Add(recu);

        // Si une facture existe, on met à jour son statut.
        var facture = await _contexte.Factures
            .FirstOrDefaultAsync(f => f.ReservationId == reservationId);

        if (facture is not null)
        {
            var nouveauPaye = reservation.MontantPaye +
                (type == Constantes.Remboursement ? -montant : montant);

            facture.Statut = nouveauPaye >= reservation.MontantTotal
                ? Constantes.FacturePayee
                : Constantes.FactureEmise;
        }

        await _contexte.SaveChangesAsync();

        await _journal.EnregistrerAsync(
            type == Constantes.Remboursement ? "Remboursement enregistré" : "Paiement enregistré",
            "Paiement",
            paiement.Id,
            $"{reservation.Reference} — {montant:N0} FCFA — reçu {recu.Numero}");

        return paiement;
    }

    // ---------------- FACTURES ----------------

    public async Task<Facture> CreerFactureAsync(int reservationId)
    {
        _contexte.ChangeTracker.Clear();

        var existante = await _contexte.Factures
            .FirstOrDefaultAsync(f => f.ReservationId == reservationId);

        if (existante is not null)
        {
            return existante;
        }

        var reservation = await _contexte.Reservations
            .AsNoTracking()
            .Include(r => r.Paiements)
            .FirstOrDefaultAsync(r => r.Id == reservationId)
            ?? throw new InvalidOperationException("Réservation introuvable.");

        var facture = new Facture
        {
            ReservationId = reservationId,
            Numero = await CreerNumeroFactureAsync(),
            DateEmission = DateTime.Now,
            Montant = reservation.MontantTotal,
            Statut = reservation.EstSoldee
                ? Constantes.FacturePayee
                : Constantes.FactureEmise,
        };

        _contexte.Factures.Add(facture);
        await _contexte.SaveChangesAsync();

        await _journal.EnregistrerAsync(
            "Création facture", "Facture", facture.Id,
            $"{facture.Numero} — {reservation.Reference}");

        return facture;
    }

    public Task<List<Facture>> ListerFacturesAsync()
    {
        return _contexte.Factures
            .AsNoTracking()
            .Include(f => f.Reservation).ThenInclude(r => r.Client)
            .Include(f => f.Reservation).ThenInclude(r => r.Voyage).ThenInclude(v => v.VilleDepart)
            .Include(f => f.Reservation).ThenInclude(r => r.Voyage).ThenInclude(v => v.VilleArrivee)
            .Include(f => f.Reservation).ThenInclude(r => r.Passagers)
            .Include(f => f.Reservation).ThenInclude(r => r.Paiements)
            .OrderByDescending(f => f.DateEmission)
            .ToListAsync();
    }

    public Task<Facture?> ObtenirFactureAsync(int id)
    {
        return _contexte.Factures
            .AsNoTracking()
            .Include(f => f.Reservation).ThenInclude(r => r.Client)
            .Include(f => f.Reservation).ThenInclude(r => r.Voyage).ThenInclude(v => v.VilleDepart)
            .Include(f => f.Reservation).ThenInclude(r => r.Voyage).ThenInclude(v => v.VilleArrivee)
            .Include(f => f.Reservation).ThenInclude(r => r.Passagers)
            .Include(f => f.Reservation).ThenInclude(r => r.Paiements)
            .FirstOrDefaultAsync(f => f.Id == id);
    }

    // ---------------- REÇUS ----------------

    public Task<List<Recu>> ListerRecusAsync()
    {
        return _contexte.Recus
            .AsNoTracking()
            .Include(r => r.Paiement).ThenInclude(p => p.Reservation).ThenInclude(r => r.Client)
            .Include(r => r.Paiement).ThenInclude(p => p.Reservation).ThenInclude(r => r.Voyage)
                .ThenInclude(v => v.VilleDepart)
            .Include(r => r.Paiement).ThenInclude(p => p.Reservation).ThenInclude(r => r.Voyage)
                .ThenInclude(v => v.VilleArrivee)
            .OrderByDescending(r => r.DateEmission)
            .ToListAsync();
    }

    public Task<Recu?> ObtenirRecuAsync(int id)
    {
        return _contexte.Recus
            .AsNoTracking()
            .Include(r => r.Paiement).ThenInclude(p => p.Reservation).ThenInclude(r => r.Client)
            .Include(r => r.Paiement).ThenInclude(p => p.Reservation).ThenInclude(r => r.Voyage)
                .ThenInclude(v => v.VilleDepart)
            .Include(r => r.Paiement).ThenInclude(p => p.Reservation).ThenInclude(r => r.Voyage)
                .ThenInclude(v => v.VilleArrivee)
            .Include(r => r.Paiement).ThenInclude(p => p.Reservation).ThenInclude(r => r.Paiements)
            .FirstOrDefaultAsync(r => r.Id == id);
    }

    // ---------------- DÉPENSES ----------------

    public Task<List<Depense>> ListerDepensesAsync()
    {
        return _contexte.Depenses
            .AsNoTracking()
            .Include(d => d.EnregistrePar)
            .OrderByDescending(d => d.DateDepense)
            .ToListAsync();
    }

    public async Task AjouterDepenseAsync(
        DateTime date,
        string libelle,
        string categorie,
        decimal montant)
    {
        if (string.IsNullOrWhiteSpace(libelle))
        {
            throw new InvalidOperationException("Le libellé de la dépense est obligatoire.");
        }

        if (montant <= 0)
        {
            throw new InvalidOperationException("Le montant doit être supérieur à zéro.");
        }

        var depense = new Depense
        {
            DateDepense = date,
            Libelle = libelle.Trim(),
            Categorie = string.IsNullOrWhiteSpace(categorie) ? "Divers" : categorie.Trim(),
            Montant = montant,
            EnregistreParId = _session.UtilisateurId,
        };

        _contexte.Depenses.Add(depense);
        await _contexte.SaveChangesAsync();

        await _journal.EnregistrerAsync(
            "Dépense enregistrée", "Depense", depense.Id,
            $"{libelle} — {montant:N0} FCFA");
    }

    public async Task SupprimerDepenseAsync(int id)
    {
        _contexte.ChangeTracker.Clear();
        var depense = await _contexte.Depenses.FindAsync(id)
            ?? throw new InvalidOperationException("Dépense introuvable.");

        _contexte.Depenses.Remove(depense);
        await _contexte.SaveChangesAsync();

        await _journal.EnregistrerAsync(
            "Dépense supprimée", "Depense", id, depense.Libelle);
    }

    // ---------------- RAPPORTS ----------------

    public async Task<SyntheseFinanciere> CalculerSyntheseAsync(DateTime debut, DateTime fin)
    {
        var debutJour = debut.Date;
        var finExclue = fin.Date.AddDays(1);

        var paiements = await _contexte.Paiements
            .AsNoTracking()
            .Where(p => p.DatePaiement >= debutJour && p.DatePaiement < finExclue)
            .ToListAsync();

        var depenses = await _contexte.Depenses
            .AsNoTracking()
            .Where(d => d.DateDepense >= debutJour && d.DateDepense < finExclue)
            .ToListAsync();

        var reservations = await _contexte.Reservations
            .AsNoTracking()
            .CountAsync(r => r.DateReservation >= debutJour &&
                             r.DateReservation < finExclue);

        var recettes = paiements.Sum(p =>
            p.Type == Constantes.Remboursement ? -p.Montant : p.Montant);

        var totalDepenses = depenses.Sum(d => d.Montant);

        return new SyntheseFinanciere(
            recettes,
            totalDepenses,
            recettes - totalDepenses,
            paiements.Count,
            reservations);
    }

    // ---------------- NUMÉROS ----------------

    private async Task<string> CreerNumeroFactureAsync()
    {
        var prefixe = $"FAC-{DateTime.Now:yyyy}-";
        var nombre = await _contexte.Factures
            .CountAsync(f => f.Numero.StartsWith(prefixe));

        return prefixe + (nombre + 1).ToString("0000");
    }

    private async Task<string> CreerNumeroRecuAsync()
    {
        var prefixe = $"REC-{DateTime.Now:yyyy}-";
        var nombre = await _contexte.Recus
            .CountAsync(r => r.Numero.StartsWith(prefixe));

        return prefixe + (nombre + 1).ToString("0000");
    }
}
