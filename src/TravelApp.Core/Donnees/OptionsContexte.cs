using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace TravelApp.Core.Donnees;

// Cette petite classe fabrique les options de connexion à MySQL.
// Elle est utilisée au démarrage de l'application.
public static class OptionsContexte
{
    public static DbContextOptions<ContexteTravel> Construire(string chaineConnexion)
    {
        return new DbContextOptionsBuilder<ContexteTravel>()
            // UseMySql = le pilote EF Core pour MySQL (Pomelo).
            // La version 8.0.0 indique le comportement SQL à générer.
            .UseMySql(chaineConnexion, new MySqlServerVersion(new Version(8, 0, 0)))
            .Options;
    }
}

// Cette classe sert uniquement aux outils de migration ("dotnet ef").
// Au moment de créer une migration, EF a besoin de construire le contexte,
// mais il n'a pas besoin de se connecter réellement à la base.
public class FabriqueContexte : IDesignTimeDbContextFactory<ContexteTravel>
{
    public ContexteTravel CreateDbContext(string[] args)
    {
        // On lit la chaîne de connexion dans une variable d'environnement
        // pour ne jamais écrire le mot de passe dans le code.
        var chaine = Environment.GetEnvironmentVariable("TRAVELAPP_CONNEXION");

        if (string.IsNullOrWhiteSpace(chaine))
        {
            throw new InvalidOperationException(
                "Définissez la variable d'environnement TRAVELAPP_CONNEXION avant de lancer dotnet ef.");
        }

        return new ContexteTravel(OptionsContexte.Construire(chaine));
    }
}
