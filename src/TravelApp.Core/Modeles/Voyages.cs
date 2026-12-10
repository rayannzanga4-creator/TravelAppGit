namespace TravelApp.Core.Modeles;

// Un voyage proposé par l'agence : un trajet, une date, un tarif, un véhicule.
public class Voyage
{
    public int Id { get; set; }

    // Référence lisible par les humains (exemple : VYG-2026-0001).
    public string Reference { get; set; } = "";

    public int VilleDepartId { get; set; }
    public Ville VilleDepart { get; set; } = null!;

    public int VilleArriveeId { get; set; }
    public Ville VilleArrivee { get; set; } = null!;

    public DateTime DateDepart { get; set; }
    public DateTime DateArrivee { get; set; }

    // Prix d'une place, en FCFA.
    public decimal Tarif { get; set; }

    public int PlacesTotal { get; set; }

    public int? VehiculeId { get; set; }
    public Vehicule? Vehicule { get; set; }

    // Brouillon / Publié / Indisponible / Terminé / Annulé (voir Constantes).
    public string Statut { get; set; } = Constantes.VoyageBrouillon;

    // Résultat du calcul d'itinéraire, enregistré au moment de la création
    // du voyage (on ne rappelle pas Internet à chaque affichage).
    public double? DistanceKm { get; set; }
    public int? DureeMinutes { get; set; }

    // Tracé de la route au format GeoJSON, utilisé par la carte.
    public string? Geometrie { get; set; }

    // Routes alternatives (jusqu'à 3) enregistrées au format JSON.
    // Null si OSRM n'a proposé aucune autre route.
    public string? AlternativesJson { get; set; }

    // Vrai si la distance a été estimée (moteur de secours Haversine).
    public bool ItineraireEstime { get; set; }

    // Étapes intermédiaires du trajet, dans l'ordre.
    public List<EtapeVoyage> Etapes { get; set; } = new();
}

// Une étape intermédiaire d'un voyage (exemple : Douala -> Édéa -> Yaoundé).
public class EtapeVoyage
{
    public int Id { get; set; }

    public int VoyageId { get; set; }
    public Voyage Voyage { get; set; } = null!;

    // Position de l'étape dans le trajet : 1, 2, 3...
    public int Ordre { get; set; }

    public int VilleId { get; set; }
    public Ville Ville { get; set; } = null!;
}
