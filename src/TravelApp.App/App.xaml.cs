using System.Net.Http;
using System.Windows;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using TravelApp.App.Vues;
using TravelApp.Core.Donnees;
using TravelApp.Core.Services;
using TravelApp.Itineraire;

namespace TravelApp.App;

public partial class App : Application
{
    // Ce conteneur regroupe les services (base de données, moteurs, etc.)
    // pour les partager entre les fenêtres.
    public static IHost Hote { get; private set; } = null!;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // On charge appsettings.json, puis appsettings.Local.json
        // (ce dernier contient le mot de passe et n'est pas versionné).
        var constructeur = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
        {
            ContentRootPath = AppContext.BaseDirectory,
        });
        constructeur.Configuration.AddJsonFile("appsettings.Local.json", optional: true);

        // ---- Lecture de la chaîne de connexion ----
        var chaineConnexion = constructeur.Configuration["Connexion:Chaine"];

        if (string.IsNullOrWhiteSpace(chaineConnexion))
        {
            MessageBox.Show(
                "La chaîne de connexion est absente.\n\n" +
                "Ouvrez le fichier appsettings.Local.json (à côté de l'exécutable) " +
                "et renseignez la section Connexion:Chaine.",
                "TravelAPP",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            Shutdown();
            return;
        }

        // ---- Enregistrement des services ----
        var options = OptionsContexte.Construire(chaineConnexion);

        // Chaque service reçoit son propre contexte de base, et un nouveau
        // service est créé à chaque demande (AddTransient). Ainsi, deux pages
        // qui se chargent en même temps ne se marchent pas dessus (EF refuse
        // deux requêtes simultanées sur un même contexte).
        constructeur.Services.AddTransient(_ => new ContexteTravel(options));
        constructeur.Services.AddSingleton<SessionUtilisateur>();
        constructeur.Services.AddTransient<ServiceAuthentification>();
        constructeur.Services.AddTransient<ServiceJournal>();
        constructeur.Services.AddTransient<ServiceDestinations>();
        constructeur.Services.AddTransient<ServiceClients>();
        constructeur.Services.AddTransient<ServiceVehicules>();
        constructeur.Services.AddTransient<ServiceReservations>();
        constructeur.Services.AddTransient<ServicePaiements>();
        constructeur.Services.AddTransient<ServiceUtilisateurs>();
        constructeur.Services.AddTransient<ServiceTableauDeBord>();
        constructeur.Services.AddTransient<ServiceAdministration>();
        // ---- Moteur d'itinéraire : OSRM en ligne, Haversine en secours ----
        var adresseOsrm = constructeur.Configuration["Itineraire:Osrm"]
                          ?? "https://router.project-osrm.org";
        var vitesse = double.TryParse(constructeur.Configuration["Itineraire:VitesseMoyenneKmh"], out var v)
            ? v
            : 65;
        var delai = int.TryParse(constructeur.Configuration["Itineraire:DelaiSecondes"], out var d)
            ? d
            : 8;

        var clientHttp = new HttpClient { Timeout = TimeSpan.FromSeconds(delai) };

        // Recherche des coordonnées d'une ville (Nominatim / OpenStreetMap).
        // Le service demande un User-Agent qui identifie l'application.
        var clientGeocodage = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
        clientGeocodage.DefaultRequestHeaders.UserAgent.ParseAdd("TravelApp/1.0 (projet scolaire)");
        constructeur.Services.AddSingleton(new ServiceGeocodage(clientGeocodage));

        constructeur.Services.AddSingleton(new MoteurOsrm(clientHttp, adresseOsrm));
        constructeur.Services.AddSingleton(new MoteurHaversine(vitesse));
        constructeur.Services.AddTransient<ServiceItineraire>();
        constructeur.Services.AddTransient<ServiceVoyages>();

        Hote = constructeur.Build();
        await Hote.StartAsync();

        // ---- Préparation de la base (tables + comptes) ----
        try
        {
            var contexte = Hote.Services.GetRequiredService<ContexteTravel>();
            await InitialisationBase.PreparerAsync(contexte);
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                "Impossible de préparer la base de données.\n\n" + ex.Message,
                "TravelAPP",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            Shutdown();
            return;
        }

        // ---- Ouverture de l'écran de connexion ----
        var fenetreConnexion = new FenetreConnexion();
        fenetreConnexion.Show();
    }

    protected override async void OnExit(ExitEventArgs e)
    {
        if (Hote is not null)
        {
            await Hote.StopAsync();
        }
        base.OnExit(e);
    }
}
