using Microsoft.EntityFrameworkCore;
using TravelApp.Core.Donnees;
using TravelApp.Core.Modeles;
using TravelApp.Core.Services;

namespace TravelApp.Tests;

// Tests de la modification d'un client et de sa photo,
// toujours avec la base en mémoire pour ne pas toucher à MySQL.
public class TestsClientsModification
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

    [Fact]
    public async Task Modification_met_a_jour_les_champs_du_client()
    {
        var (contexte, session) = await PreparerAsync();
        using var _ = contexte;

        var service = CreerService(contexte, session);
        var client = await service.AjouterAsync(
            "Essomba", "Jean", "699000000", null, null, "CNI-1");

        await service.ModifierAsync(
            client.Id, " Essomba ", "Jean-Paul ", " 677111111 ", "jp@example.com ", " Douala ", " PASSEPORT-9 ");

        var relu = await contexte.Clients.AsNoTracking().FirstAsync(c => c.Id == client.Id);

        Assert.Equal("Essomba", relu.Nom);
        Assert.Equal("Jean-Paul", relu.Prenom);
        Assert.Equal("677111111", relu.Telephone);
        Assert.Equal("jp@example.com", relu.Email);
        Assert.Equal("Douala", relu.Adresse);
        Assert.Equal("PASSEPORT-9", relu.NumeroPiece);
    }

    [Fact]
    public async Task Modification_refuse_un_email_invalide_et_garde_l_ancien()
    {
        var (contexte, session) = await PreparerAsync();
        using var _ = contexte;

        var service = CreerService(contexte, session);
        var client = await service.AjouterAsync(
            "Essomba", "Jean", "699000000", "jean@example.com", null, null);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.ModifierAsync(client.Id, "Essomba", "Jean", "699000000", "pas-un-email", null, null));

        var relu = await contexte.Clients.AsNoTracking().FirstAsync(c => c.Id == client.Id);
        Assert.Equal("jean@example.com", relu.Email);
    }

    [Fact]
    public async Task Modification_refuse_un_nom_ou_un_prenom_vide()
    {
        var (contexte, session) = await PreparerAsync();
        using var _ = contexte;

        var service = CreerService(contexte, session);
        var client = await service.AjouterAsync("Essomba", "Jean", "699000000", null, null, null);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.ModifierAsync(client.Id, "  ", "Jean", "699000000", null, null, null));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.ModifierAsync(client.Id, "Essomba", "", "699000000", null, null, null));
    }

    [Fact]
    public async Task Modification_d_un_client_inconnu_leve_une_erreur()
    {
        var (contexte, session) = await PreparerAsync();
        using var _ = contexte;

        var service = CreerService(contexte, session);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.ModifierAsync(999, "Essomba", "Jean", "699000000", null, null, null));
    }

    [Fact]
    public async Task Photo_du_client_est_enregistree_puis_retiree()
    {
        var (contexte, session) = await PreparerAsync();
        using var _ = contexte;

        var service = CreerService(contexte, session);
        var client = await service.AjouterAsync("Essomba", "Jean", "699000000", null, null, null);

        var photo = new byte[] { 10, 20, 30 };
        await service.EnregistrerPhotoAsync(client.Id, photo);

        var avecPhoto = await contexte.Clients.AsNoTracking().FirstAsync(c => c.Id == client.Id);
        Assert.Equal(photo, avecPhoto.Photo);

        await service.EnregistrerPhotoAsync(client.Id, null);

        var sansPhoto = await contexte.Clients.AsNoTracking().FirstAsync(c => c.Id == client.Id);
        Assert.Null(sansPhoto.Photo);
    }
}
