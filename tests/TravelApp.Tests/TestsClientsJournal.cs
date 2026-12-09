using Microsoft.EntityFrameworkCore;
using TravelApp.Core.Donnees;
using TravelApp.Core.Modeles;
using TravelApp.Core.Services;

namespace TravelApp.Tests;

// Tests du journal des actions sur les clients et la pièce d'identité,
// toujours avec la base en mémoire pour ne pas toucher à MySQL.
public class TestsClientsJournal
{
    private static ContexteTravel CreerContexte()
    {
        var options = new DbContextOptionsBuilder<ContexteTravel>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new ContexteTravel(options);
    }

    private static async Task<(ContexteTravel Contexte, SessionUtilisateur Session, int AgentId)>
        PreparerAsync()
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

        return (contexte, new SessionUtilisateur { Utilisateur = agent }, agent.Id);
    }

    private static ServiceClients CreerService(ContexteTravel contexte, SessionUtilisateur session)
    {
        return new ServiceClients(contexte, new ServiceJournal(contexte, session), session);
    }

    [Fact]
    public async Task Creation_et_modification_ecrivent_dans_le_journal()
    {
        var (contexte, session, agentId) = await PreparerAsync();
        using var _ = contexte;

        var service = CreerService(contexte, session);
        var client = await service.AjouterAsync("Essomba", "Jean", "699000000", null, null, null);
        await service.ModifierAsync(client.Id, "Essomba", "Jean", "677111111", null, null, null);

        var journaux = await contexte.Journaux.AsNoTracking().ToListAsync();

        Assert.Contains(journaux, j =>
            j.Action == "Création client" && j.Entite == "Client" && j.EntiteId == client.Id);
        Assert.Contains(journaux, j =>
            j.Action == "Modification client" && j.EntiteId == client.Id);
        Assert.All(journaux, j => Assert.Equal(agentId, j.UtilisateurId));
        Assert.All(journaux, j => Assert.Equal("Jean Essomba", j.Details));
    }

    [Fact]
    public async Task Verification_et_retrait_de_la_piece_sont_journalises()
    {
        var (contexte, session, _) = await PreparerAsync();
        using var __ = contexte;

        var service = CreerService(contexte, session);
        var client = await service.AjouterAsync("Essomba", "Jean", "699000000", null, null, null);

        await service.EnregistrerPieceAsync(client.Id, new byte[] { 1 }, new byte[] { 2 });
        await service.EnregistrerPieceAsync(client.Id, null, null);

        var journaux = await contexte.Journaux.AsNoTracking().ToListAsync();

        Assert.Contains(journaux, j => j.Action == "Pièce d'identité vérifiée" && j.EntiteId == client.Id);
        Assert.Contains(journaux, j => j.Action == "Pièce d'identité retirée" && j.EntiteId == client.Id);
    }

    [Fact]
    public async Task Desactivation_est_journalisee_avec_le_nom_du_client()
    {
        var (contexte, session, _) = await PreparerAsync();
        using var __ = contexte;

        var service = CreerService(contexte, session);
        var client = await service.AjouterAsync("Essomba", "Jean", "699000000", null, null, null);

        await service.ChangerActifAsync(client.Id, false);

        var journal = await contexte.Journaux.AsNoTracking()
            .SingleAsync(j => j.Action == "Désactivation client");

        Assert.Equal("Client", journal.Entite);
        Assert.Equal(client.Id, journal.EntiteId);
        Assert.Equal("Jean Essomba", journal.Details);
    }

    [Fact]
    public async Task Photo_modifiee_est_journalisee()
    {
        var (contexte, session, _) = await PreparerAsync();
        using var __ = contexte;

        var service = CreerService(contexte, session);
        var client = await service.AjouterAsync("Essomba", "Jean", "699000000", null, null, null);

        await service.EnregistrerPhotoAsync(client.Id, new byte[] { 7, 8, 9 });

        Assert.True(await contexte.Journaux.AnyAsync(j =>
            j.Action == "Photo client modifiée" && j.EntiteId == client.Id));
    }
}
