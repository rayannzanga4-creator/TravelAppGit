namespace TravelApp.Core.Modeles;

// Un rôle donne les droits d'accès dans l'application.
// Exemple : "Administrateur" voit tout, "AgentComptable" voit les paiements.
public class Role
{
    public int Id { get; set; }

    // Nom du rôle (Administrateur, AgentVoyage, ...).
    public string Nom { get; set; } = "";
}

// Un utilisateur est une personne qui peut se connecter à l'application.
// Les 4 acteurs (admin, agent voyage, comptable, agent réservation) sont
// tous des utilisateurs, seul leur rôle change.
public class Utilisateur
{
    public int Id { get; set; }

    public string Nom { get; set; } = "";
    public string Prenom { get; set; } = "";

    // Identifiant de connexion (unique dans la base).
    public string Login { get; set; } = "";

    // Le mot de passe n'est JAMAIS stocké en clair : on stocke son empreinte
    // (hachage BCrypt), impossible à "décoder".
    public string MotDePasseHache { get; set; } = "";

    // Clé étrangère vers le rôle.
    public int RoleId { get; set; }
    public Role Role { get; set; } = null!;

    // Un compte désactivé ne peut plus se connecter.
    public bool Actif { get; set; } = true;

    // Photo de profil (facultative), stockée en base pour être visible
    // depuis n'importe quel poste de l'agence.
    public byte[]? Photo { get; set; }

    public DateTime DateCreation { get; set; } = DateTime.Now;
    public DateTime? DerniereConnexion { get; set; }

    // Nom affiché dans l'application (non enregistré en base).
    public string NomComplet => (Prenom + " " + Nom).Trim();

    // Initiales utilisées quand il n'y a pas de photo (ex. "JD").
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
