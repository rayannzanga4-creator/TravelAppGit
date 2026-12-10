using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TravelApp.Core.Modeles;
using TravelApp.Core.Services;

namespace TravelApp.App.ViewModels;

// Le ViewModel de la page Destinations.
// Il gère trois listes liées : pays -> villes -> lieux touristiques.
public partial class VueModeleDestinations : ObservableObject
{
    private readonly ServiceDestinations _service;
    private readonly ServiceGeocodage _geocodage;

    // ----- Les trois listes affichées -----
    public ObservableCollection<Pays> Pays { get; } = new();
    public ObservableCollection<Ville> Villes { get; } = new();
    public ObservableCollection<LieuTouristique> Lieux { get; } = new();

    // ----- L'élément sélectionné dans chaque liste -----
    [ObservableProperty]
    private Pays? paysSelectionne;

    [ObservableProperty]
    private Ville? villeSelectionnee;

    // ----- Les champs des formulaires d'ajout -----
    [ObservableProperty]
    private string nouveauPays = "";

    [ObservableProperty]
    private string nouveauNomVille = "";

    [ObservableProperty]
    private string nouvelleLatitude = "";

    [ObservableProperty]
    private string nouvelleLongitude = "";

    [ObservableProperty]
    private string nouveauLieu = "";

    [ObservableProperty]
    private string nouvelleDescription = "";

    // ----- Message d'erreur affiché en rouge -----
    [ObservableProperty]
    private string messageErreur = "";

    public VueModeleDestinations(ServiceDestinations service, ServiceGeocodage geocodage)
    {
        _service = service;
        _geocodage = geocodage;
    }

    // Appelé quand la page s'affiche.
    public async Task ChargerAsync()
    {
        MessageErreur = "";
        try
        {
            await RafraichirPaysAsync();
        }
        catch (Exception ex)
        {
            MessageErreur = "Impossible de charger les pays : " + ex.Message;
        }
    }

    // Quand on choisit un pays, on charge ses villes.
    partial void OnPaysSelectionneChanged(Pays? value)
    {
        _ = ChargerVillesAsync();
    }

    // Quand on choisit une ville, on charge ses lieux.
    partial void OnVilleSelectionneeChanged(Ville? value)
    {
        _ = ChargerLieuxAsync();
    }

    // ---------------- CHARGEMENT ----------------

    private async Task RafraichirPaysAsync()
    {
        var liste = await _service.ListerPaysAsync();

        var paysGarde = PaysSelectionne?.Id;

        Pays.Clear();
        foreach (var p in liste)
        {
            Pays.Add(p);
        }

        // On remet la sélection sur le même pays si possible. Au premier
        // affichage, on choisit le premier pays pour montrer ses villes
        // sans obliger l'utilisateur à cliquer.
        PaysSelectionne = Pays.FirstOrDefault(p => p.Id == paysGarde)
                          ?? Pays.FirstOrDefault();
    }

    private async Task ChargerVillesAsync()
    {
        Villes.Clear();
        Lieux.Clear();
        VilleSelectionnee = null;

        if (PaysSelectionne is null)
        {
            return;
        }

        try
        {
            var liste = await _service.ListerVillesAsync(PaysSelectionne.Id);
            foreach (var v in liste)
            {
                Villes.Add(v);
            }
        }
        catch (Exception ex)
        {
            MessageErreur = "Impossible de charger les villes : " + ex.Message;
        }
    }

    private async Task ChargerLieuxAsync()
    {
        Lieux.Clear();

        if (VilleSelectionnee is null)
        {
            return;
        }

        try
        {
            var liste = await _service.ListerLieuxAsync(VilleSelectionnee.Id);
            foreach (var l in liste)
            {
                Lieux.Add(l);
            }
        }
        catch (Exception ex)
        {
            MessageErreur = "Impossible de charger les lieux : " + ex.Message;
        }
    }

    // ---------------- ACTIONS SUR LES PAYS ----------------

    [RelayCommand]
    private async Task AjouterPaysAsync()
    {
        MessageErreur = "";
        try
        {
            await _service.AjouterPaysAsync(NouveauPays);
            NouveauPays = "";
            await RafraichirPaysAsync();
        }
        catch (Exception ex)
        {
            MessageErreur = ex.Message;
        }
    }

    [RelayCommand]
    private async Task SupprimerPaysAsync()
    {
        MessageErreur = "";

        if (PaysSelectionne is null)
        {
            MessageErreur = "Choisissez d'abord un pays à supprimer.";
            return;
        }

        try
        {
            await _service.SupprimerPaysAsync(PaysSelectionne.Id);
            await RafraichirPaysAsync();
        }
        catch (Exception ex)
        {
            MessageErreur = ex.Message;
        }
    }

    // ---------------- ACTIONS SUR LES VILLES ----------------

    // Cherche la ville sur OpenStreetMap et remplit latitude + longitude.
    [RelayCommand]
    private async Task ChercherCoordonneesAsync()
    {
        MessageErreur = "";

        if (PaysSelectionne is null)
        {
            MessageErreur = "Choisissez d'abord un pays.";
            return;
        }

        var nom = NouveauNomVille.Trim();

        if (nom.Length == 0)
        {
            MessageErreur = "Saisissez le nom de la ville à rechercher.";
            return;
        }

        try
        {
            var coordonnees = await _geocodage.ChercherAsync(nom, PaysSelectionne.Nom);

            if (coordonnees is null)
            {
                MessageErreur = $"Ville « {nom} » introuvable. Vérifiez l'orthographe " +
                                "ou saisissez les coordonnées à la main.";
                return;
            }

            // ToString avec InvariantCulture donne un point décimal ("5.48"),
            // format attendu par le champ latitude / longitude.
            NouvelleLatitude = coordonnees.Value.Latitude.ToString("0.######", CultureInfo.InvariantCulture);
            NouvelleLongitude = coordonnees.Value.Longitude.ToString("0.######", CultureInfo.InvariantCulture);
        }
        catch (Exception ex)
        {
            MessageErreur = "Recherche impossible (connexion Internet ?) : " + ex.Message;
        }
    }

    [RelayCommand]
    private async Task AjouterVilleAsync()
    {
        MessageErreur = "";

        if (PaysSelectionne is null)
        {
            MessageErreur = "Choisissez d'abord un pays.";
            return;
        }

        // On accepte la virgule comme séparateur décimal (ex. "4,0511").
        var texteLatitude = NouvelleLatitude.Replace(',', '.');
        var texteLongitude = NouvelleLongitude.Replace(',', '.');

        if (!double.TryParse(texteLatitude, NumberStyles.Any, CultureInfo.InvariantCulture, out var latitude)
            || !double.TryParse(texteLongitude, NumberStyles.Any, CultureInfo.InvariantCulture, out var longitude))
        {
            MessageErreur = "Latitude et longitude doivent être des nombres (ex. 4.0511 / 9.7679).";
            return;
        }

        try
        {
            await _service.AjouterVilleAsync(PaysSelectionne.Id, NouveauNomVille, latitude, longitude);
            NouveauNomVille = "";
            NouvelleLatitude = "";
            NouvelleLongitude = "";
            await ChargerVillesAsync();
        }
        catch (Exception ex)
        {
            MessageErreur = ex.Message;
        }
    }

    [RelayCommand]
    private async Task SupprimerVilleAsync()
    {
        MessageErreur = "";

        if (VilleSelectionnee is null)
        {
            MessageErreur = "Choisissez d'abord une ville à supprimer.";
            return;
        }

        try
        {
            await _service.SupprimerVilleAsync(VilleSelectionnee.Id);
            await ChargerVillesAsync();
        }
        catch (Exception ex)
        {
            MessageErreur = ex.Message;
        }
    }

    // ---------------- ACTIONS SUR LES LIEUX ----------------

    [RelayCommand]
    private async Task AjouterLieuAsync()
    {
        MessageErreur = "";

        if (VilleSelectionnee is null)
        {
            MessageErreur = "Choisissez d'abord une ville.";
            return;
        }

        try
        {
            await _service.AjouterLieuAsync(VilleSelectionnee.Id, NouveauLieu, NouvelleDescription);
            NouveauLieu = "";
            NouvelleDescription = "";
            await ChargerLieuxAsync();
        }
        catch (Exception ex)
        {
            MessageErreur = ex.Message;
        }
    }

    [RelayCommand]
    private async Task SupprimerLieuAsync()
    {
        MessageErreur = "";

        var lieu = LieuSelectionne;
        if (lieu is null)
        {
            MessageErreur = "Choisissez d'abord un lieu à supprimer.";
            return;
        }

        try
        {
            await _service.SupprimerLieuAsync(lieu.Id);
            await ChargerLieuxAsync();
        }
        catch (Exception ex)
        {
            MessageErreur = ex.Message;
        }
    }

    // Le lieu sélectionné dans la troisième liste.
    [ObservableProperty]
    private LieuTouristique? lieuSelectionne;
}
