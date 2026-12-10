using Microsoft.EntityFrameworkCore;
using TravelApp.Core.Donnees;
using TravelApp.Core.Modeles;

namespace TravelApp.Core.Services;

// Un véhicule de la flotte, avec l'occupation de ses sièges
// sur son prochain voyage (les places sont attribuées aux passagers).
public class VehiculeSuivi
{
    public Vehicule Vehicule { get; set; } = null!;

    public Voyage? ProchainVoyage { get; set; }

    public int SiegesOccupes { get; set; }

    public int SiegesLibres =>
        ProchainVoyage is null ? 0 : Math.Max(0, ProchainVoyage.PlacesTotal - SiegesOccupes);

    // Textes prêts à afficher dans la liste.
    public string ProchainDepart => ProchainVoyage is null
        ? "Aucun voyage planifié"
        : $"{ProchainVoyage.VilleDepart.Nom} → {ProchainVoyage.VilleArrivee.Nom} — " +
          $"{ProchainVoyage.DateDepart:dd/MM/yyyy HH:mm}";

    public string Occupation => ProchainVoyage is null
        ? ""
        : $"{SiegesOccupes} occupé(s) / {SiegesLibres} libre(s)";
}

// Gère les types de transport et les véhicules de l'agence.
public class ServiceVehicules
{
    private readonly ContexteTravel _contexte;
    private readonly ServiceJournal _journal;

    public ServiceVehicules(ContexteTravel contexte, ServiceJournal journal)
    {
        _contexte = contexte;
        _journal = journal;
    }

    // ---------------- TYPES DE TRANSPORT ----------------

    public Task<List<TypeTransport>> ListerTypesAsync()
    {
        return _contexte.TypesTransport
            .AsNoTracking()
            .OrderBy(t => t.Libelle)
            .ToListAsync();
    }

    public async Task AjouterTypeAsync(string libelle)
    {
        libelle = libelle.Trim();

        if (libelle.Length == 0)
        {
            throw new InvalidOperationException("Le libellé du type est obligatoire.");
        }

        if (await _contexte.TypesTransport.AnyAsync(t => t.Libelle == libelle))
        {
            throw new InvalidOperationException($"Le type « {libelle} » existe déjà.");
        }

        _contexte.TypesTransport.Add(new TypeTransport { Libelle = libelle });
        await _contexte.SaveChangesAsync();
        await _journal.EnregistrerAsync("Création type de transport", "TypeTransport", null, libelle);
    }

    // ---------------- VÉHICULES ----------------

    public Task<List<Vehicule>> ListerAsync()
    {
        return _contexte.Vehicules
            .AsNoTracking()
            .Include(v => v.TypeTransport)
            .OrderBy(v => v.Immatriculation)
            .ToListAsync();
    }

    // La flotte avec, pour chaque véhicule, son prochain voyage et
    // le nombre de sièges déjà pris par les réservations non annulées.
    public async Task<List<VehiculeSuivi>> ListerAvecOccupationAsync()
    {
        var maintenant = DateTime.Now;

        var vehicules = await ListerAsync();

        var voyages = await _contexte.Voyages
            .AsNoTracking()
            .Include(v => v.VilleDepart)
            .Include(v => v.VilleArrivee)
            .Where(v => v.VehiculeId != null &&
                        v.DateDepart >= maintenant &&
                        v.Statut != Constantes.VoyageAnnule)
            .OrderBy(v => v.DateDepart)
            .ToListAsync();

        var idsVoyages = voyages.Select(v => v.Id).ToList();

        var occupees = await _contexte.Passagers
            .AsNoTracking()
            .Where(p => idsVoyages.Contains(p.Reservation.VoyageId) &&
                        p.Reservation.Statut != Constantes.ReservationAnnulee)
            .GroupBy(p => p.Reservation.VoyageId)
            .Select(g => new { VoyageId = g.Key, Nombre = g.Count() })
            .ToListAsync();

        return vehicules
            .Select(vehicule =>
            {
                // Les voyages sont triés par date : le premier trouvé
                // est le prochain départ de ce véhicule.
                var voyage = voyages.FirstOrDefault(v => v.VehiculeId == vehicule.Id);

                return new VehiculeSuivi
                {
                    Vehicule = vehicule,
                    ProchainVoyage = voyage,
                    SiegesOccupes = voyage is null
                        ? 0
                        : occupees.FirstOrDefault(o => o.VoyageId == voyage.Id)?.Nombre ?? 0,
                };
            })
            .ToList();
    }

    public async Task AjouterAsync(
        int typeTransportId,
        string immatriculation,
        int capacite,
        string statut)
    {
        immatriculation = immatriculation.Trim();

        if (immatriculation.Length == 0)
        {
            throw new InvalidOperationException("L'immatriculation est obligatoire.");
        }

        if (capacite <= 0)
        {
            throw new InvalidOperationException("La capacité doit être supérieure à zéro.");
        }

        if (await _contexte.Vehicules.AnyAsync(v =>
                v.Immatriculation == immatriculation))
        {
            throw new InvalidOperationException(
                $"Le véhicule « {immatriculation} » existe déjà.");
        }

        if (!await _contexte.TypesTransport.AnyAsync(t => t.Id == typeTransportId))
        {
            throw new InvalidOperationException("Choisissez un type de transport.");
        }

        var vehicule = new Vehicule
        {
            TypeTransportId = typeTransportId,
            Immatriculation = immatriculation,
            Capacite = capacite,
            Statut = statut,
        };

        _contexte.Vehicules.Add(vehicule);
        await _contexte.SaveChangesAsync();
        await _journal.EnregistrerAsync(
            "Création véhicule", "Vehicule", vehicule.Id, immatriculation);
    }

    public async Task ModifierAsync(
        int id,
        int typeTransportId,
        string immatriculation,
        int capacite,
        string statut)
    {
        _contexte.ChangeTracker.Clear();
        var vehicule = await _contexte.Vehicules.FindAsync(id)
            ?? throw new InvalidOperationException("Véhicule introuvable.");

        immatriculation = immatriculation.Trim();

        if (immatriculation.Length == 0)
        {
            throw new InvalidOperationException("L'immatriculation est obligatoire.");
        }

        if (capacite <= 0)
        {
            throw new InvalidOperationException("La capacité doit être supérieure à zéro.");
        }

        if (await _contexte.Vehicules.AnyAsync(v =>
                v.Id != id && v.Immatriculation == immatriculation))
        {
            throw new InvalidOperationException(
                $"Le véhicule « {immatriculation} » existe déjà.");
        }

        vehicule.TypeTransportId = typeTransportId;
        vehicule.Immatriculation = immatriculation;
        vehicule.Capacite = capacite;
        vehicule.Statut = statut;

        await _contexte.SaveChangesAsync();
        await _journal.EnregistrerAsync(
            "Modification véhicule", "Vehicule", vehicule.Id, immatriculation);
    }

    public async Task SupprimerAsync(int id)
    {
        _contexte.ChangeTracker.Clear();
        var vehicule = await _contexte.Vehicules.FindAsync(id)
            ?? throw new InvalidOperationException("Véhicule introuvable.");

        if (await _contexte.Voyages.AnyAsync(v => v.VehiculeId == id))
        {
            throw new InvalidOperationException(
                "Impossible : ce véhicule est utilisé par un voyage.");
        }

        _contexte.Vehicules.Remove(vehicule);
        await _contexte.SaveChangesAsync();
        await _journal.EnregistrerAsync(
            "Suppression véhicule", "Vehicule", id, vehicule.Immatriculation);
    }
}
