using Microsoft.EntityFrameworkCore;
using TravelApp.Core.Donnees;
using TravelApp.Core.Modeles;

namespace TravelApp.Core.Services;

// Enregistre les actions importantes dans la table Journaux.
// Exemple : "Création réservation", "Paiement enregistré".
public class ServiceJournal
{
    private readonly ContexteTravel _contexte;
    private readonly SessionUtilisateur _session;

    public ServiceJournal(ContexteTravel contexte, SessionUtilisateur session)
    {
        _contexte = contexte;
        _session = session;
    }

    public async Task EnregistrerAsync(
        string action,
        string? entite = null,
        int? entiteId = null,
        string? details = null)
    {
        _contexte.Journaux.Add(new Journal
        {
            DateAction = DateTime.Now,
            UtilisateurId = _session.UtilisateurId,
            Action = action,
            Entite = entite,
            EntiteId = entiteId,
            Details = details,
        });

        await _contexte.SaveChangesAsync();
    }

    // Les dernières actions, de la plus récente à la plus ancienne.
    public Task<List<Journal>> ListerAsync(int maximum = 300)
    {
        return _contexte.Journaux
            .AsNoTracking()
            .Include(j => j.Utilisateur)
            .OrderByDescending(j => j.DateAction)
            .Take(maximum)
            .ToListAsync();
    }
}
