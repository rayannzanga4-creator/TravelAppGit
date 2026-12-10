namespace TravelApp.Core.Modeles;

// Un paiement (acompte, solde) ou un remboursement lié à une réservation.
public class Paiement
{
    public int Id { get; set; }

    public int ReservationId { get; set; }
    public Reservation Reservation { get; set; } = null!;

    public DateTime DatePaiement { get; set; } = DateTime.Now;

    // Montant encaissé en FCFA.
    public decimal Montant { get; set; }

    // "Espèces", "Mobile Money", "Virement"...
    public string ModePaiement { get; set; } = "Espèces";

    // "Paiement" ou "Remboursement".
    public string Type { get; set; } = "Paiement";

    public string? Reference { get; set; }

    // L'employé qui a enregistré l'opération (traçabilité).
    public int? EnregistreParId { get; set; }
    public Utilisateur? EnregistrePar { get; set; }
}

// Une facture émise pour une réservation.
public class Facture
{
    public int Id { get; set; }

    public int ReservationId { get; set; }
    public Reservation Reservation { get; set; } = null!;

    // Numéro lisible (exemple : FAC-2026-0001).
    public string Numero { get; set; } = "";

    public DateTime DateEmission { get; set; } = DateTime.Now;
    public decimal Montant { get; set; }
    public string Statut { get; set; } = "Émise";
}

// Un reçu imprimé après chaque paiement.
public class Recu
{
    public int Id { get; set; }

    public int PaiementId { get; set; }
    public Paiement Paiement { get; set; } = null!;

    // Numéro lisible (exemple : REC-2026-0001).
    public string Numero { get; set; } = "";

    public DateTime DateEmission { get; set; } = DateTime.Now;
    public decimal Montant { get; set; }
}

// Une dépense de l'agence (carburant, salaires, loyer...).
public class Depense
{
    public int Id { get; set; }

    public DateTime DateDepense { get; set; } = DateTime.Now;
    public string Libelle { get; set; } = "";
    public string Categorie { get; set; } = "";
    public decimal Montant { get; set; }

    public int? EnregistreParId { get; set; }
    public Utilisateur? EnregistrePar { get; set; }
}
