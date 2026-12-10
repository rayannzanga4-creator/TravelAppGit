using TravelApp.Itineraire;

namespace TravelApp.Tests;

// Tests du moteur de secours : on vérifie qu'un trajet connu
// (Douala -> Yaoundé, environ 234 km par la route) donne une valeur plausible.
public class TestsHaversine
{
    [Fact]
    public async Task Douala_Vers_Yaounde_Donne_Une_Estimation_Plausible()
    {
        // On prépare le moteur avec 65 km/h de vitesse moyenne.
        var moteur = new MoteurHaversine(65);

        // Coordonnées : Douala (4.0511 N, 9.7679 E) -> Yaoundé (3.8480 N, 11.5021 E).
        var resultat = await moteur.CalculerAsync(
            new Position(4.0511, 9.7679),
            new Position(3.8480, 11.5021),
            Array.Empty<Position>());

        Assert.NotNull(resultat);
        Assert.True(resultat!.Estime);
        Assert.InRange(resultat.DistanceKm, 200, 280);
    }
}
