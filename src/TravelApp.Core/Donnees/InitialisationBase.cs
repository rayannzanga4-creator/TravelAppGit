using Microsoft.EntityFrameworkCore;
using TravelApp.Core.Modeles;

namespace TravelApp.Core.Donnees;

// Prépare la base au démarrage :
// 1) crée ou met à jour les tables (migrations),
// 2) crée les 4 rôles,
// 3) crée les 4 comptes de connexion par défaut.
public static class InitialisationBase
{
    // Les comptes créés uniquement s'ils n'existent pas déjà.
    // Les mots de passe seront hachés (BCrypt) avant d'être enregistrés.
    private static readonly (string Login, string MotDePasse, string Nom, string Prenom, string Role)[] ComptesParDefaut =
    {
        ("admin",       "Admin@2026",       "Administrateur", "",            Constantes.RoleAdministrateur),
        ("voyage",      "Voyage@2026",      "Agent",          "Voyage",      Constantes.RoleAgentVoyage),
        ("comptable",   "Comptable@2026",   "Agent",          "Comptable",   Constantes.RoleAgentComptable),
        ("reservation", "Reservation@2026", "Agent",          "Réservation", Constantes.RoleAgentReservation),
    };

    public static async Task PreparerAsync(ContexteTravel contexte)
    {
        // 1) Applique les migrations en attente (crée les tables au premier lancement).
        await contexte.Database.MigrateAsync();

        // 2) Crée les 4 rôles s'ils manquent.
        string[] nomsRoles =
        {
            Constantes.RoleAdministrateur,
            Constantes.RoleAgentVoyage,
            Constantes.RoleAgentComptable,
            Constantes.RoleAgentReservation,
        };

        foreach (var nom in nomsRoles)
        {
            if (!await contexte.Roles.AnyAsync(r => r.Nom == nom))
            {
                contexte.Roles.Add(new Role { Nom = nom });
            }
        }
        await contexte.SaveChangesAsync();

        // 3) Crée les 4 comptes s'ils manquent.
        foreach (var compte in ComptesParDefaut)
        {
            var dejaPresent = await contexte.Utilisateurs
                .AnyAsync(u => u.Login == compte.Login);

            if (dejaPresent)
            {
                continue;
            }

            var role = await contexte.Roles.FirstAsync(r => r.Nom == compte.Role);

            contexte.Utilisateurs.Add(new Utilisateur
            {
                Login = compte.Login,
                Nom = compte.Nom,
                Prenom = compte.Prenom,
                RoleId = role.Id,
                // HashPassword transforme le mot de passe en empreinte irréversible.
                MotDePasseHache = BCrypt.Net.BCrypt.HashPassword(compte.MotDePasse),
            });
        }
        await contexte.SaveChangesAsync();

        // 4) Paramètres par défaut (nom de l'agence et quota de stockage).
        var parametresParDefaut = new[]
        {
            (Cle: Constantes.ParametreNomAgence, Valeur: "TravelAPP"),
            (Cle: Constantes.ParametreQuotaBaseMo, Valeur: "500"),
        };

        foreach (var parametre in parametresParDefaut)
        {
            if (!await contexte.Parametres.AnyAsync(p => p.Cle == parametre.Cle))
            {
                contexte.Parametres.Add(new Parametre
                {
                    Cle = parametre.Cle,
                    Valeur = parametre.Valeur,
                });
            }
        }
        await contexte.SaveChangesAsync();
    }
}
