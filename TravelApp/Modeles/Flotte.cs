namespace TravelApp.Core.Modeles;

// Type de moyen de transport (Bus, Minibus, Voiture...).
public class TypeTransport
{
    public int Id { get; set; }
    public string Libelle { get; set; } = "";
}

// Un véhicule de l'agence, affecté aux voyages.
public class Vehicule
{
    public int Id { get; set; }
    public string Immatriculation { get; set; } = "";

    public int TypeTransportId { get; set; }
    public TypeTransport TypeTransport { get; set; } = null!;

    // Nombre de places assises du véhicule.
    public int Capacite { get; set; }

    // "Disponible", "En maintenance", "Hors service"...
    public string Statut { get; set; } = "Disponible";
}
