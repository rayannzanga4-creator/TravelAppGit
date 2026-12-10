using Microsoft.EntityFrameworkCore;
using TravelApp.Core.Donnees;
using TravelApp.Core.Services;

namespace TravelApp.Tests;

// Tests du module Destinations, sans MySQL :
// on utilise une petite base en mémoire qui vit le temps du test.
public class TestsDestinations
{
    // Crée un contexte isolé (une base neuve à chaque test).
    private static ContexteTravel CreerContexte()
    {
        var options = new DbContextOptionsBuilder<ContexteTravel>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new ContexteTravel(options);
    }

    [Fact]
    public async Task AjouterPays_puis_lister()
    {
        using var contexte = CreerContexte();
        var service = new ServiceDestinations(contexte);

        await service.AjouterPaysAsync("Cameroun");
        var pays = await service.ListerPaysAsync();

        Assert.Single(pays);
        Assert.Equal("Cameroun", pays[0].Nom);
    }

    [Fact]
    public async Task AjouterPays_refuse_les_doublons()
    {
        using var contexte = CreerContexte();
        var service = new ServiceDestinations(contexte);

        await service.AjouterPaysAsync("Cameroun");

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.AjouterPaysAsync("Cameroun"));
    }

    [Fact]
    public async Task AjouterVille_refuse_des_coordonnees_invalides()
    {
        using var contexte = CreerContexte();
        var service = new ServiceDestinations(contexte);

        await service.AjouterPaysAsync("Cameroun");
        var pays = (await service.ListerPaysAsync())[0];

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.AjouterVilleAsync(pays.Id, "Douala", 200, 9.7));
    }

    [Fact]
    public async Task SupprimerPays_refuse_si_il_contient_des_villes()
    {
        using var contexte = CreerContexte();
        var service = new ServiceDestinations(contexte);

        await service.AjouterPaysAsync("Cameroun");
        var pays = (await service.ListerPaysAsync())[0];
        await service.AjouterVilleAsync(pays.Id, "Douala", 4.0511, 9.7679);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.SupprimerPaysAsync(pays.Id));
    }

    [Fact]
    public async Task Lieu_est_bien_rattache_a_sa_ville()
    {
        using var contexte = CreerContexte();
        var service = new ServiceDestinations(contexte);

        await service.AjouterPaysAsync("Cameroun");
        var pays = (await service.ListerPaysAsync())[0];
        await service.AjouterVilleAsync(pays.Id, "Kribi", 2.9333, 9.9167);
        var ville = (await service.ListerVillesAsync(pays.Id))[0];

        await service.AjouterLieuAsync(ville.Id, "Chutes de la Lobé", "Chutes au bord de la mer");

        var lieux = await service.ListerLieuxAsync(ville.Id);
        Assert.Single(lieux);
        Assert.Equal("Chutes de la Lobé", lieux[0].Nom);
    }
}
