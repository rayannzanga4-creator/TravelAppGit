namespace TravelApp.Core.Modeles;

// Une réservation concerne un client et un voyage précis.
public class Reservation
{
    public int Id { get; set; }

    // Référence lisible (exemple : RES-2026-0001).
    public string Reference { get; set; } = "";

    public int ClientId { get; set; }
    public Client Client { get; set; } = null!;

    public int VoyageId { get; set; }
    public Voyage Voyage { get; set; } = null!;

    public DateTime DateReservation { get; set; } = DateTime.Now;

    // En attente / Confirmée / Annulée (voir Constantes).
    public string Statut { get; set; } = Constantes.ReservationEnAttente;

    // Montant total à payer (tarif du voyage x nombre de passagers).
    public decimal MontantTotal { get; set; }

    // L'employé qui a créé la réservation (traçabilité).
    public int? CreeParId { get; set; }
    public Utilisateur? CreePar { get; set; }

    public DateTime? DateAnnulation { get; set; }
    public string? MotifAnnulation { get; set; }

    // Les passagers de cette réservation.
    public List<Passager> Passagers { get; set; } = new();

    // Les paiements liés à cette réservation.
    public List<Paiement> Paiements { get; set; } = new();

    // ----- Propriétés calculées (non enregistrées en base) -----

    public int NombrePassagers => Passagers.Count;

    // Somme des paiements moins les remboursements.
    public decimal MontantPaye => Paiements.Sum(p =>
        p.Type == Constantes.Remboursement ? -p.Montant : p.Montant);

    // Ce qu'il reste à payer (jamais négatif pour l'affichage).
    public decimal Solde => Math.Max(0, MontantTotal - MontantPaye);

    public bool EstSoldee => Solde == 0;

    public string Trajet => Voyage is null
        ? ""
        : $"{Voyage.VilleDepart.Nom} → {Voyage.VilleArrivee.Nom}";
}

// Un passager voyage avec une place précise dans le véhicule.
public class Passager
{
    public int Id { get; set; }

    public int ReservationId { get; set; }
    public Reservation Reservation { get; set; } = null!;

    public string Nom { get; set; } = "";
    public string Prenom { get; set; } = "";
    public string? Telephone { get; set; }

    // Numéro de place (1, 2, 3...). La disponibilité est vérifiée
    // dans le service avant l'enregistrement.
    public int NumeroPlace { get; set; }
}
