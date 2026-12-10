using Microsoft.EntityFrameworkCore;
using TravelApp.Core.Donnees;
using TravelApp.Core.Modeles;
using TravelApp.Core.Services;

namespace TravelApp.Tests;

// Tests des réservations (places attribuées) et des paiements (plafonds),
// toujours avec la base en mémoire pour ne pas toucher à MySQL.
public class TestsReservationsEtPaiements
{
    private static ContexteTravel CreerContexte()
    {
        var options = new DbContextOptionsBuilder<ContexteTravel>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new ContexteTravel(options);
    }

    // Prépare deux villes, un client et un voyage publié à 2 places.
    private static async Task<(ContexteTravel Contexte, int VoyageId, int ClientId)> PreparerAsync(
        int places = 2,
        string statut = Constantes.VoyagePublie)
    {
        var contexte = CreerContexte();

        var pays = new Pays { Nom = "Cameroun" };
        var douala = new Ville { Nom = "Douala", Pays = pays, Latitude = 4.05, Longitude = 9.76 };
        var kribi = new Ville { Nom = "Kribi", Pays = pays, Latitude = 2.93, Longitude = 9.91 };

        var client = new Client
        {
            Nom = "Essomba",
            Prenom = "Jean",
            Telephone = "699000000",
        };

        var voyage = new Voyage
        {
            Reference = "V-2026-0001",
            VilleDepart = douala,
            VilleArrivee = kribi,
            DateDepart = DateTime.Now.AddDays(3),
            DateArrivee = DateTime.Now.AddDays(3).AddHours(3),
            Tarif = 10_000,
            PlacesTotal = places,
            Statut = statut,
        };

        contexte.AddRange(pays, douala, kribi, client, voyage);
        await contexte.SaveChangesAsync();

        return (contexte, voyage.Id, client.Id);
    }

    private static ServiceReservations CreerServiceReservations(ContexteTravel contexte)
    {
        var session = new SessionUtilisateur();
        return new ServiceReservations(contexte, new ServiceJournal(contexte, session));
    }

    private static ServicePaiements CreerServicePaiements(ContexteTravel contexte)
    {
        var session = new SessionUtilisateur();
        return new ServicePaiements(contexte, new ServiceJournal(contexte, session), session);
    }

    [Fact]
    public async Task Reservation_attribue_les_premieres_places_libres()
    {
        var (contexte, voyageId, clientId) = await PreparerAsync(places: 3);
        using var _ = contexte;

        var service = CreerServiceReservations(contexte);

        var reservation = await service.CreerAsync(voyageId, clientId, new List<PassagerSaisi>
        {
            new() { Nom = "Essomba", Prenom = "Jean" },
            new() { Nom = "Mballa", Prenom = "Aline" },
        });

        Assert.Equal(2, reservation.NombrePassagers);
        Assert.Equal(20_000, reservation.MontantTotal);
        Assert.Equal(new[] { 1, 2 }, reservation.Passagers.Select(p => p.NumeroPlace).OrderBy(n => n));
    }

    [Fact]
    public async Task Reservation_refuse_si_plus_de_passagers_que_de_places()
    {
        var (contexte, voyageId, clientId) = await PreparerAsync(places: 1);
        using var _ = contexte;

        var service = CreerServiceReservations(contexte);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.CreerAsync(voyageId, clientId, new List<PassagerSaisi>
            {
                new() { Nom = "Essomba", Prenom = "Jean" },
                new() { Nom = "Mballa", Prenom = "Aline" },
            }));
    }

    [Fact]
    public async Task Annulation_libere_les_places()
    {
        var (contexte, voyageId, clientId) = await PreparerAsync(places: 1);
        using var _ = contexte;

        var service = CreerServiceReservations(contexte);
        var passagers = new List<PassagerSaisi>
        {
            new() { Nom = "Essomba", Prenom = "Jean" },
        };

        var premiere = await service.CreerAsync(voyageId, clientId, passagers);
        await service.AnnulerAsync(premiere.Id, "Empêchement");

        // La place est de nouveau libre : on peut réserver.
        var seconde = await service.CreerAsync(voyageId, clientId, passagers);
        Assert.Equal(1, seconde.Passagers[0].NumeroPlace);
    }

    [Fact]
    public async Task Reservation_refusee_si_le_voyage_n_est_pas_publie()
    {
        var (contexte, voyageId, clientId) = await PreparerAsync(statut: Constantes.VoyageBrouillon);
        using var _ = contexte;

        var service = CreerServiceReservations(contexte);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.CreerAsync(voyageId, clientId, new List<PassagerSaisi>
            {
                new() { Nom = "Essomba", Prenom = "Jean" },
            }));
    }

    [Fact]
    public async Task Paiement_refuse_de_depasser_le_solde_et_cree_un_recu()
    {
        var (contexte, voyageId, clientId) = await PreparerAsync(places: 2);
        using var _ = contexte;

        var reservations = CreerServiceReservations(contexte);
        var paiements = CreerServicePaiements(contexte);

        var reservation = await reservations.CreerAsync(voyageId, clientId, new List<PassagerSaisi>
        {
            new() { Nom = "Essomba", Prenom = "Jean" },
            new() { Nom = "Mballa", Prenom = "Aline" },
        });

        await paiements.EnregistrerAsync(
            reservation.Id, 5_000, "Espèces", Constantes.Paiement, null);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            paiements.EnregistrerAsync(
                reservation.Id, 20_000, "Espèces", Constantes.Paiement, null));

        var recus = await paiements.ListerRecusAsync();
        Assert.Single(recus);
        Assert.Equal(5_000, recus[0].Montant);
    }

    [Fact]
    public async Task Remboursement_refuse_de_depasser_le_montant_paye()
    {
        var (contexte, voyageId, clientId) = await PreparerAsync();
        using var _ = contexte;

        var reservations = CreerServiceReservations(contexte);
        var paiements = CreerServicePaiements(contexte);

        var reservation = await reservations.CreerAsync(voyageId, clientId, new List<PassagerSaisi>
        {
            new() { Nom = "Essomba", Prenom = "Jean" },
        });

        await paiements.EnregistrerAsync(
            reservation.Id, 4_000, "Mobile Money", Constantes.Paiement, "MOMO-1");

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            paiements.EnregistrerAsync(
                reservation.Id, 5_000, "Mobile Money", Constantes.Remboursement, null));
    }

    [Fact]
    public async Task Synthese_calcule_recettes_moins_depenses()
    {
        var (contexte, voyageId, clientId) = await PreparerAsync();
        using var _ = contexte;

        var reservations = CreerServiceReservations(contexte);
        var paiements = CreerServicePaiements(contexte);

        var reservation = await reservations.CreerAsync(voyageId, clientId, new List<PassagerSaisi>
        {
            new() { Nom = "Essomba", Prenom = "Jean" },
        });

        await paiements.EnregistrerAsync(
            reservation.Id, 6_000, "Espèces", Constantes.Paiement, null);

        await paiements.AjouterDepenseAsync(
            DateTime.Today, "Carburant", "Carburant", 2_000);

        var synthese = await paiements.CalculerSyntheseAsync(DateTime.Today, DateTime.Today);

        Assert.Equal(6_000, synthese.Recettes);
        Assert.Equal(2_000, synthese.Depenses);
        Assert.Equal(4_000, synthese.Solde);
        Assert.Equal(1, synthese.NombrePaiements);
        Assert.Equal(1, synthese.NombreReservations);
    }
}
