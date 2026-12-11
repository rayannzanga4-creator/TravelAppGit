namespace TravelApp.Core.Modeles;

// Un pays (le Cameroun pour commencer, mais la table est générique).
public class Pays
{
    public int Id { get; set; }
    public string Nom { get; set; } = "";
}

// Une ville : c'est elle qui porte les coordonnées GPS utilisées
// pour calculer les itinéraires.
public class Ville
{
    public int Id { get; set; }
    public string Nom { get; set; } = "";

    public int PaysId { get; set; }
    public Pays Pays { get; set; } = null!;

    // Latitude et longitude en degrés décimaux (exemple Douala : 4.0511 / 9.7679).
    public double Latitude { get; set; }
    public double Longitude { get; set; }
}

// Un lieu touristique rattaché à une ville (exemple : Chutes de la Lobé à Kribi).
public class LieuTouristique
{
    public int Id { get; set; }
    public string Nom { get; set; } = "";
    public string? Description { get; set; }

    public int VilleId { get; set; }
    public Ville Ville { get; set; } = null!;
}
