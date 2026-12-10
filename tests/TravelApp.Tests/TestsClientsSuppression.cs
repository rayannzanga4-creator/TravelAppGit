using Microsoft.EntityFrameworkCore;
using TravelApp.Core.Donnees;
using TravelApp.Core.Modeles;
using TravelApp.Core.Services;

namespace TravelApp.Tests;

// Tests de la suppression et de la désactivation d'un client,
// toujours avec la base en mémoire pour ne pas toucher à MySQL.
public class TestsClientsSuppression
{
    private static ContexteTravel CreerContexte()
    {
        var options = new DbContextOptionsBuilder<ContexteTravel>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new ContexteTravel(options);
    }

    private static async Task<(ContexteTravel Contexte, SessionUtilisateur Session)> PreparerAsync()
    {
        var contexte = CreerContexte();

        var role = new Role { Nom = "AgentReservation" };
        var agent = new Utilisateur
        {
            Nom = "Mballa",
            Prenom = "Aline",
            Login = "aline",
            MotDePasseHache = "x",
            Role = role,
        };

        contexte.AddRange(role, agent);
        await contexte.SaveChangesAsync();

        return (contexte, new SessionUtilisateur { Utilisateur = agent });
    }

    private static ServiceClients CreerService(ContexteTravel contexte, SessionUtilisateur session)
    {
        return new ServiceClients(contexte, new ServiceJournal(contexte, session), session);
    }

    // Ajoute un voyage publié, pour pouvoir créer une réservation.
    private static async Task<int> AjouterVoyageAsync(ContexteTravel contexte)
    {
        var pays = new Pays { Nom = "Cameroun" };
        var douala = new Ville { Nom = "Douala", Pays = pays, Latitude = 4.05, Longitude = 9.76 };
        var kribi = new Ville { Nom = "Kribi", Pays = pays, Latitude = 2.93, Longitude = 9.91 };

        var voyage = new Voyage
        {
            Reference = "V-2026-0001",
            VilleDepart = douala,
            VilleArrivee = kribi,
            DateDepart = DateTime.Now.AddDays(3),
            DateArrivee = DateTime.Now.AddDays(3).AddHours(3),
            Tarif = 10_000,
            PlacesTotal = 2,
            Statut = Constantes.VoyagePublie,
        };

        contexte.AddRange(pays, douala, kribi, voyage);
        await contexte.SaveChangesAsync();

        return voyage.Id;
    }

    [Fact]
    public async Task Suppression_retire_un_client_sans_reservation()
    {
        var (contexte, session) = await PreparerAsync();
        using var _ = contexte;

        var service = CreerService(contexte, session);
        var client = await service.AjouterAsync("Essomba", "Jean", "699000000", null, null, null);

        await service.SupprimerAsync(client.Id);

        Assert.False(await contexte.Clients.AnyAsync(c => c.Id == client.Id));
    }

    [Fact]
    public async Task Suppression_refusee_si_le_client_a_une_reservation()
    {
        var (contexte, session) = await PreparerAsync();
        using var _ = contexte;

        var service = CreerService(contexte, session);
        var client = await service.AjouterAsync("Essomba", "Jean", "699000000", null, null, null);
        var voyageId = await AjouterVoyageAsync(contexte);

        contexte.Reservations.Add(new Reservation
        {
            Reference = "RES-2026-0001",
            ClientId = client.Id,
            VoyageId = voyageId,
            MontantTotal = 10_000,
        });
        await contexte.SaveChangesAsync();

        var erreur = await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.SupprimerAsync(client.Id));

        Assert.Contains("désactivez-le", erreur.Message);
        Assert.True(await contexte.Clients.AnyAsync(c => c.Id == client.Id));
    }

    [Fact]
    public async Task Suppression_d_un_client_inconnu_leve_une_erreur()
    {
        var (contexte, session) = await PreparerAsync();
        using var _ = contexte;

        var service = CreerService(contexte, session);

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.SupprimerAsync(999));
    }

    [Fact]
    public async Task Client_desactive_puis_reactive_change_d_etat()
    {
        var (contexte, session) = await PreparerAsync();
        using var _ = contexte;

        var service = CreerService(contexte, session);
        var client = await service.AjouterAsync("Essomba", "Jean", "699000000", null, null, null);

        await service.ChangerActifAsync(client.Id, false);
        Assert.Empty(await service.ListerActifsAsync());

        await service.ChangerActifAsync(client.Id, true);
        Assert.Single(await service.ListerActifsAsync());
    }
}
