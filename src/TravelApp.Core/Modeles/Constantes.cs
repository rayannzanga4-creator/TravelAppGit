namespace TravelApp.Core.Modeles;

// Ce fichier regroupe les textes "fixes" utilisés partout dans l'application.
// On évite ainsi les fautes de frappe en écrivant le texte plusieurs fois.
public static class Constantes
{
    // Les 4 rôles de l'application (les 4 acteurs du cahier des charges).
    public const string RoleAdministrateur = "Administrateur";
    public const string RoleAgentVoyage = "AgentVoyage";
    public const string RoleAgentComptable = "AgentComptable";
    public const string RoleAgentReservation = "AgentReservation";

    // Les états possibles d'un voyage.
    public const string VoyageBrouillon = "Brouillon";
    public const string VoyagePublie = "Publié";
    public const string VoyageIndisponible = "Indisponible";
    public const string VoyageTermine = "Terminé";
    public const string VoyageAnnule = "Annulé";

    // Les états possibles d'une réservation.
    public const string ReservationEnAttente = "En attente";
    public const string ReservationConfirmee = "Confirmée";
    public const string ReservationAnnulee = "Annulée";

    // Les types d'opération financière.
    public const string Paiement = "Paiement";
    public const string Remboursement = "Remboursement";

    // Les états possibles d'une facture.
    public const string FactureEmise = "Émise";
    public const string FacturePayee = "Payée";

    // Clés des paramètres enregistrés dans la table Parametres.
    public const string ParametreNomAgence = "NomAgence";
    public const string ParametreQuotaBaseMo = "QuotaBaseMo";
}
