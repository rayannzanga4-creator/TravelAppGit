using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using TravelApp.Core.Modeles;

namespace TravelApp.App.ViewModels;

// Un élément du menu latéral.
// "Icone" est un petit dessin (police Segoe MDL2 Assets, déjà présente dans Windows).
public partial class ElementMenu : ObservableObject
{
    public ElementMenu(string texte, string icone)
    {
        Texte = texte;
        Icone = icone;
    }

    public string Texte { get; }

    public string Icone { get; }

    // Vrai quand la page de ce bouton est affichée (le bouton est alors coloré).
    [ObservableProperty]
    private bool actif;
}

// Le ViewModel de la fenêtre principale.
// Il prépare les informations affichées et le menu selon le rôle connecté.
public class VueModelePrincipal
{
    public Utilisateur Utilisateur { get; }

    public string Role => Utilisateur.Role?.Nom ?? "";

    public string NomComplet => (Utilisateur.Prenom + " " + Utilisateur.Nom).Trim();

    public string MessageBienvenue => $"Bienvenue {NomComplet} — connecté en tant que {Role}.";

    // Initiales affichées dans le rond de l'avatar (ex. "JD").
    public string Initiales { get; }

    public ObservableCollection<ElementMenu> Menu { get; } = new();

    public VueModelePrincipal(Utilisateur utilisateur)
    {
        Utilisateur = utilisateur;
        Initiales = CalculerInitiales();
        ConstruireMenu();
    }

    private string CalculerInitiales()
    {
        var prenom = string.IsNullOrWhiteSpace(Utilisateur.Prenom) ? "" : Utilisateur.Prenom[..1];
        var nom = string.IsNullOrWhiteSpace(Utilisateur.Nom) ? "" : Utilisateur.Nom[..1];
        return (prenom + nom).ToUpper();
    }

    // Chaque rôle ne voit que les modules auxquels il a droit.
    private void ConstruireMenu()
    {
        switch (Role)
        {
            case Constantes.RoleAdministrateur:
                Menu.Add(new ElementMenu("Tableau de bord", "\uE80F"));
                Menu.Add(new ElementMenu("Clients", "\uE716"));
                Menu.Add(new ElementMenu("Voyages", "\uE707"));
                Menu.Add(new ElementMenu("Destinations", "\uE774"));
                Menu.Add(new ElementMenu("Véhicules", "\uE804"));
                Menu.Add(new ElementMenu("Réservations", "\uE8A5"));
                Menu.Add(new ElementMenu("Billets", "\uE7C3"));
                Menu.Add(new ElementMenu("Paiements", "\uE8C7"));
                Menu.Add(new ElementMenu("Factures & reçus", "\uE8A5"));
                Menu.Add(new ElementMenu("Dépenses", "\uE8C7"));
                Menu.Add(new ElementMenu("Rapports", "\uE8A5"));
                Menu.Add(new ElementMenu("Utilisateurs", "\uE716"));
                Menu.Add(new ElementMenu("Paramètres & base", "\uE713"));
                break;

            case Constantes.RoleAgentVoyage:
                Menu.Add(new ElementMenu("Tableau de bord", "\uE80F"));
                Menu.Add(new ElementMenu("Voyages & itinéraires", "\uE707"));
                Menu.Add(new ElementMenu("Destinations", "\uE774"));
                Menu.Add(new ElementMenu("Véhicules", "\uE804"));
                break;

            case Constantes.RoleAgentComptable:
                Menu.Add(new ElementMenu("Tableau de bord", "\uE80F"));
                Menu.Add(new ElementMenu("Paiements & caisse", "\uE8C7"));
                Menu.Add(new ElementMenu("Factures & reçus", "\uE8A5"));
                Menu.Add(new ElementMenu("Dépenses", "\uE8C7"));
                Menu.Add(new ElementMenu("Rapports", "\uE8A5"));
                break;

            case Constantes.RoleAgentReservation:
                Menu.Add(new ElementMenu("Tableau de bord", "\uE80F"));
                Menu.Add(new ElementMenu("Clients", "\uE716"));
                Menu.Add(new ElementMenu("Réservations", "\uE8A5"));
                Menu.Add(new ElementMenu("Billets", "\uE7C3"));
                break;
        }

        // Au démarrage, c'est le tableau de bord qui est affiché.
        if (Menu.Count > 0)
        {
            Menu[0].Actif = true;
        }
    }

    // Colore le bouton de la page affichée et éteint les autres.
    public void ActiverMenu(string texte)
    {
        foreach (var element in Menu)
        {
            element.Actif = element.Texte == texte;
        }
    }
}
