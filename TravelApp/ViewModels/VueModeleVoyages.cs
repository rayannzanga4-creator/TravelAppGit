using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using TravelApp.Core.Modeles;
using TravelApp.Core.Services;

namespace TravelApp.App.ViewModels;

// Le ViewModel de la page Voyages.
public partial class VueModeleVoyages : ObservableObject
{
    private readonly ServiceVoyages _service;

    public ObservableCollection<Voyage> Voyages { get; } = new();

    [ObservableProperty]
    private Voyage? voyageSelectionne;

    [ObservableProperty]
    private string messageErreur = "";

    public VueModeleVoyages(ServiceVoyages service)
    {
        _service = service;
    }

    // ----- Textes affichés au-dessus de la carte -----

    public string TitreTrajet => VoyageSelectionne is null
        ? "Aucun voyage sélectionné"
        : $"{VoyageSelectionne.VilleDepart.Nom} → {VoyageSelectionne.VilleArrivee.Nom}";

    // Distance affichée en grand et en cyan au-dessus de la carte.
    public string TexteDistance => VoyageSelectionne?.DistanceKm is null
        ? "—"
        : $"{VoyageSelectionne.DistanceKm:0.#} km";

    // Durée affichée en grand et en or au-dessus de la carte.
    public string TexteDuree => VoyageSelectionne?.DureeMinutes is null
        ? "—"
        : FormaterDuree(VoyageSelectionne.DureeMinutes);

    // Référence du voyage (exemple : V-20261206-001).
    public string TexteReference => VoyageSelectionne?.Reference ?? "";

    public string EtiquetteItineraire
    {
        get
        {
            if (VoyageSelectionne is null)
            {
                return "";
            }

            return VoyageSelectionne.ItineraireEstime
                ? "Estimation (hors ligne)"
                : "Itinéraire OSRM";
        }
    }

    // ----- Chargement et suppression -----

    public async Task ChargerAsync(int? idASelectionner = null)
    {
        MessageErreur = "";

        try
        {
            var liste = await _service.ListerVoyagesAsync();

            Voyages.Clear();
            foreach (var voyage in liste)
            {
                Voyages.Add(voyage);
            }

            VoyageSelectionne = idASelectionner is null
                ? Voyages.FirstOrDefault()
                : Voyages.FirstOrDefault(v => v.Id == idASelectionner) ?? Voyages.FirstOrDefault();
        }
        catch (Exception ex)
        {
            MessageErreur = "Impossible de charger les voyages : " + ex.Message;
        }
    }

    public async Task SupprimerSelectionneAsync()
    {
        if (VoyageSelectionne is null)
        {
            return;
        }

        await _service.SupprimerAsync(VoyageSelectionne.Id);
        await ChargerAsync();
    }

    private static string FormaterDuree(int? minutes)
    {
        if (minutes is null)
        {
            return "durée inconnue";
        }

        var heures = minutes.Value / 60;
        var reste = minutes.Value % 60;

        return heures > 0 ? $"{heures} h {reste:00}" : $"{reste} min";
    }

    // Quand la sélection change, on met à jour les textes de la carte.
    partial void OnVoyageSelectionneChanged(Voyage? value)
    {
        OnPropertyChanged(nameof(TitreTrajet));
        OnPropertyChanged(nameof(TexteDistance));
        OnPropertyChanged(nameof(TexteDuree));
        OnPropertyChanged(nameof(TexteReference));
        OnPropertyChanged(nameof(EtiquetteItineraire));
    }
}
