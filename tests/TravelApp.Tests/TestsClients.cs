using Microsoft.EntityFrameworkCore;
using TravelApp.Core.Donnees;
using TravelApp.Core.Modeles;
using TravelApp.Core.Services;

namespace TravelApp.Tests;

// Tests des clients et de la pièce d'identité filmée à la webcam,
// toujours avec la base en mémoire pour ne pas toucher à MySQL.
public class TestsClients
{
    private static ContexteTravel CreerContexte()
    {
        var options = new DbContextOptionsBuilder<ContexteTravel>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new ContexteTravel(options);
    }

    // Prépare un agent connecté (celui qui filme et vérifie la pièce).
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

        var session = new SessionUtilisateur { Utilisateur = agent };
        return (contexte, session, agent.Id);
    }

    private static ServiceClients CreerService(ContexteTravel contexte, SessionUtilisateur session)
    {
        return new ServiceClients(contexte, new ServiceJournal(contexte, session), session);
    }

    [Fact]
    public async Task Ajout_client_nettoie_les_champs_et_garde_le_client_actif()
    {
        var (contexte, session, _) = await PreparerAsync();
        using var _ = contexte;

        var service = CreerService(contexte, session);

        var client = await service.AjouterAsync(
            " Essomba ", " Jean ", " 699000000 ", " jean@example.com ", "   ", " CNI-123 ");

        Assert.True(client.Id > 0);
        Assert.Equal("Essomba", client.Nom);
        Assert.Equal("Jean", client.Prenom);
        Assert.Equal("699000000", client.Telephone);
        Assert.Equal("jean@example.com", client.Email);
        Assert.Null(client.Adresse);
        Assert.Equal("CNI-123", client.NumeroPiece);
        Assert.True(client.Actif);
    }

    [Fact]
    public async Task Ajout_client_refuse_un_nom_vide_ou_un_email_invalide()
    {
        var (contexte, session, _) = await PreparerAsync();
        using var _ = contexte;

        var service = CreerService(contexte, session);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.AjouterAsync("", "Jean", "699000000", null, null, null));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.AjouterAsync("Essomba", "Jean", "699000000", "pas-un-email", null, null));
    }

    [Fact]
    public async Task Piece_filmee_est_marquee_verifiee_par_l_agent_connecte()
    {
        var (contexte, session, agentId) = await PreparerAsync();
        using var _ = contexte;

        var service = CreerService(contexte, session);
        var client = await service.AjouterAsync("Essomba", "Jean", "699000000", null, null, null);

        var recto = new byte[] { 1, 2, 3 };
        var verso = new byte[] { 4, 5, 6 };

        await service.EnregistrerPieceAsync(client.Id, recto, verso);

        var relu = await contexte.Clients.AsNoTracking().FirstAsync(c => c.Id == client.Id);

        Assert.True(relu.PieceVerifiee);
        Assert.Equal(agentId, relu.PieceVerifieeParId);
        Assert.NotNull(relu.PieceVerifieeLe);
        Assert.Equal(recto, relu.PieceRecto);
        Assert.Equal(verso, relu.PieceVerso);
    }

    [Fact]
    public async Task Retirer_la_piece_annule_la_verification()
    {
        var (contexte, session, _) = await PreparerAsync();
        using var _ = contexte;

        var service = CreerService(contexte, session);
        var client = await service.AjouterAsync("Essomba", "Jean", "699000000", null, null, null);

        await service.EnregistrerPieceAsync(client.Id, new byte[] { 1 }, new byte[] { 2 });
        await service.EnregistrerPieceAsync(client.Id, null, null);

        var relu = await contexte.Clients.AsNoTracking().FirstAsync(c => c.Id == client.Id);

        Assert.False(relu.PieceVerifiee);
        Assert.Null(relu.PieceVerifieeLe);
        Assert.Null(relu.PieceVerifieeParId);
        Assert.Null(relu.PieceRecto);
        Assert.Null(relu.PieceVerso);
    }

    [Fact]
    public async Task Recherche_trouve_le_client_par_nom_ou_telephone()
    {
        var (contexte, session, _) = await PreparerAsync();
        using var _ = contexte;

        var service = CreerService(contexte, session);
        await service.AjouterAsync("Essomba", "Jean", "699000000", null, null, null);
        await service.AjouterAsync("Mballa", "Aline", "677111111", null, null, null);

        var parNom = await service.ListerAsync("Essomba");
        var parTelephone = await service.ListerAsync("6771");

        Assert.Single(parNom);
        Assert.Equal("Essomba", parNom[0].Nom);

        Assert.Single(parTelephone);
        Assert.Equal("Mballa", parTelephone[0].Nom);
    }

    [Fact]
    public async Task Liste_des_actifs_exclut_les_clients_desactives()
    {
        var (contexte, session, _) = await PreparerAsync();
        using var _ = contexte;

        var service = CreerService(contexte, session);
        var garde = await service.AjouterAsync("Essomba", "Jean", "699000000", null, null, null);
        var parti = await service.AjouterAsync("Mballa", "Aline", "677111111", null, null, null);

        await service.ChangerActifAsync(parti.Id, false);

        var actifs = await service.ListerActifsAsync();

        Assert.Single(actifs);
        Assert.Equal(garde.Id, actifs[0].Id);
    }
}
