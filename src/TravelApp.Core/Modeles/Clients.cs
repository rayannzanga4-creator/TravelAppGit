namespace TravelApp.Core.Modeles;

// Un client de l'agence. C'est une personne qui réserve des voyages,
// mais qui ne se connecte pas à l'application (ce n'est pas un utilisateur).
public class Client
{
    public int Id { get; set; }

    public string Nom { get; set; } = "";
    public string Prenom { get; set; } = "";

    public string Telephone { get; set; } = "";
    public string? Email { get; set; }
    public string? Adresse { get; set; }

    // Numéro de pièce d'identité (CNI ou passeport), utile pour le billet.
    public string? NumeroPiece { get; set; }

    // Photo du client (facultative), pour l'afficher dans les listes.
    public byte[]? Photo { get; set; }

    // Photos recto et verso de la pièce d'identité, filmées à la webcam
    // par l'agent quand le client est reçu à l'agence.
    public byte[]? PieceRecto { get; set; }
    public byte[]? PieceVerso { get; set; }

    // Qui a contrôlé la pièce et quand. Reste vide tant que
    // la pièce n'a pas été filmée.
    public DateTime? PieceVerifieeLe { get; set; }
    public int? PieceVerifieeParId { get; set; }
    public Utilisateur? PieceVerifieePar { get; set; }

    // Vrai si une pièce a été filmée (pour l'afficher dans la liste).
    public bool PieceVerifiee => PieceVerifieeLe is not null;

    // Un client "inactif" est conservé pour l'historique mais n'est plus proposé.
    public bool Actif { get; set; } = true;

    public DateTime DateCreation { get; set; } = DateTime.Now;

    // Propriétés calculées (non enregistrées en base) pour l'affichage.
    public string NomComplet => (Prenom + " " + Nom).Trim();

    public string Contact =>
        string.IsNullOrWhiteSpace(Telephone) ? (Email ?? "") : Telephone;

    public string Initiales
    {
        get
        {
            var p = string.IsNullOrWhiteSpace(Prenom) ? "" : Prenom[..1];
            var n = string.IsNullOrWhiteSpace(Nom) ? "" : Nom[..1];
            return (p + n).ToUpper();
        }
    }
}
