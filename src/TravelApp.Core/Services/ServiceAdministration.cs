using System.Data;
using Microsoft.EntityFrameworkCore;
using TravelApp.Core.Donnees;
using TravelApp.Core.Modeles;

namespace TravelApp.Core.Services;

// Une ligne du tableau "nombre d'enregistrements par table".
public record CompteurTable(string Nom, int Nombre);

// Paramètres de l'application et informations sur la base de données.
public class ServiceAdministration
{
    private readonly ContexteTravel _contexte;
    private readonly ServiceJournal _journal;

    public ServiceAdministration(ContexteTravel contexte, ServiceJournal journal)
    {
        _contexte = contexte;
        _journal = journal;
    }

    // ---------------- PARAMÈTRES ----------------

    public async Task<string> LireParametreAsync(string cle, string valeurParDefaut)
    {
        var parametre = await _contexte.Parametres
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Cle == cle);

        return parametre?.Valeur ?? valeurParDefaut;
    }

    public async Task EnregistrerParametreAsync(string cle, string valeur)
    {
        _contexte.ChangeTracker.Clear();

        var parametre = await _contexte.Parametres
            .FirstOrDefaultAsync(p => p.Cle == cle);

        if (parametre is null)
        {
            _contexte.Parametres.Add(new Parametre
            {
                Cle = cle,
                Valeur = valeur.Trim(),
            });
        }
        else
        {
            parametre.Valeur = valeur.Trim();
        }

        await _contexte.SaveChangesAsync();

        await _journal.EnregistrerAsync(
            "Modification paramètre", "Parametre", null, $"{cle} = {valeur}");
    }

    public Task<string> NomAgenceAsync()
    {
        return LireParametreAsync(Constantes.ParametreNomAgence, "TravelAPP");
    }

    public async Task<decimal> QuotaBaseMoAsync()
    {
        var texte = await LireParametreAsync(Constantes.ParametreQuotaBaseMo, "500");

        return decimal.TryParse(texte, out var valeur) && valeur > 0
            ? valeur
            : 500;
    }

    // ---------------- BASE DE DONNÉES ----------------

    // Taille totale de la base, en méga-octets.
    public async Task<decimal> TailleBaseMoAsync()
    {
        var connexion = _contexte.Database.GetDbConnection();
        var etaitFermee = connexion.State != ConnectionState.Open;

        if (etaitFermee)
        {
            await connexion.OpenAsync();
        }

        try
        {
            await using var commande = connexion.CreateCommand();
            commande.CommandText =
                "SELECT COALESCE(ROUND(SUM(data_length + index_length) / 1024 / 1024, 1), 0) " +
                "FROM information_schema.TABLES WHERE table_schema = DATABASE()";

            var resultat = await commande.ExecuteScalarAsync();
            return Convert.ToDecimal(resultat ?? 0);
        }
        finally
        {
            if (etaitFermee)
            {
                await connexion.CloseAsync();
            }
        }
    }

    // Nombre d'enregistrements dans chaque table (vue "santé de la base").
    public async Task<List<CompteurTable>> CompterLignesAsync()
    {
        return new List<CompteurTable>
        {
            new("Clients", await _contexte.Clients.CountAsync()),
            new("Voyages", await _contexte.Voyages.CountAsync()),
            new("Réservations", await _contexte.Reservations.CountAsync()),
            new("Passagers", await _contexte.Passagers.CountAsync()),
            new("Paiements", await _contexte.Paiements.CountAsync()),
            new("Factures", await _contexte.Factures.CountAsync()),
            new("Reçus", await _contexte.Recus.CountAsync()),
            new("Dépenses", await _contexte.Depenses.CountAsync()),
            new("Utilisateurs", await _contexte.Utilisateurs.CountAsync()),
            new("Villes", await _contexte.Villes.CountAsync()),
            new("Véhicules", await _contexte.Vehicules.CountAsync()),
            new("Journal", await _contexte.Journaux.CountAsync()),
        };
    }
}
