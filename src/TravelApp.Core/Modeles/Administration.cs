namespace TravelApp.Core.Modeles;

// Le journal enregistre les actions importantes (qui a fait quoi et quand).
public class Journal
{
    public int Id { get; set; }

    public DateTime DateAction { get; set; } = DateTime.Now;

    // L'utilisateur qui a fait l'action (facultatif si le compte a été supprimé).
    public int? UtilisateurId { get; set; }
    public Utilisateur? Utilisateur { get; set; }

    // Exemple : "Connexion", "Création réservation", "Désactivation compte".
    public string Action { get; set; } = "";

    // Sur quel type d'élément (Reservation, Voyage, Utilisateur...).
    public string? Entite { get; set; }

    // Identifiant de l'élément concerné.
    public int? EntiteId { get; set; }

    // Détails libres pour comprendre l'action.
    public string? Details { get; set; }
}

// Les paramètres de l'application (une ligne par réglage).
// Exemple : "QuotaBaseMo" = "500".
public class Parametre
{
    public int Id { get; set; }
    public string Cle { get; set; } = "";
    public string Valeur { get; set; } = "";
}
