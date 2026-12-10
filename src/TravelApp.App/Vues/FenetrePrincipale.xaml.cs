using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Extensions.DependencyInjection;
using TravelApp.App.Services;
using TravelApp.App.ViewModels;
using TravelApp.Core.Modeles;
using TravelApp.Core.Services;

namespace TravelApp.App.Vues;

// Fenêtre principale affichée après une connexion réussie.
// Son contenu dépend du rôle de l'utilisateur connecté.
public partial class FenetrePrincipale : Window
{
    private readonly Utilisateur _utilisateur;
    private readonly ServiceUtilisateurs _utilisateurs;

    public FenetrePrincipale(Utilisateur utilisateur)
    {
        InitializeComponent();

        _utilisateur = utilisateur;
        _utilisateurs = App.Hote.Services.GetRequiredService<ServiceUtilisateurs>();

        DataContext = new VueModelePrincipal(utilisateur);

        AvatarUtilisateur.Photo = OutilsPhoto.VersImage(utilisateur.Photo);
        AvatarUtilisateur.Initiales = utilisateur.Initiales;

        // On affiche le tableau de bord au démarrage.
        ZoneContenu.Content = new PageTableauDeBord();
    }

    // Entrée dans la recherche du haut : on ouvre la page Réservations filtrée.
    private void RechercheGlobale_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            OuvrirRecherche(ChampRechercheGlobale.Text);
        }
    }

    // Ctrl+K : le curseur saute dans la recherche.
    private void Fenetre_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.K && Keyboard.Modifiers == ModifierKeys.Control)
        {
            ChampRechercheGlobale.Focus();
            e.Handled = true;
        }
    }

    private void OuvrirRecherche(string texte)
    {
        texte = texte.Trim();

        if (texte.Length == 0 || DataContext is not VueModelePrincipal modele)
        {
            return;
        }

        // La page Réservations n'est proposée qu'aux rôles qui y ont droit.
        if (!modele.Menu.Any(m => m.Texte == "Réservations"))
        {
            return;
        }

        TitrePage.Text = "Réservations";
        modele.ActiverMenu("Réservations");
        ZoneContenu.Content = new PageReservations(texte);
        ChampRechercheGlobale.Text = "";
    }

    // Clic sur un élément du menu latéral : on change la page affichée.
    private void Menu_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button bouton || bouton.Tag is not string texte)
        {
            return;
        }

        TitrePage.Text = texte;

        // On colore le bouton de la page choisie.
        if (DataContext is VueModelePrincipal modele)
        {
            modele.ActiverMenu(texte);
        }

        ZoneContenu.Content = texte switch
        {
            "Tableau de bord" => new PageTableauDeBord(),
            "Clients" => new PageClients(),
            "Voyages" => new PageVoyages(),
            "Voyages & itinéraires" => new PageVoyages(),
            "Destinations" => new PageDestinations(),
            "Véhicules" => new PageVehicules(),
            "Réservations" => new PageReservations(),
            "Billets" => new PageBillets(),
            "Paiements" => new PagePaiements(),
            "Paiements & caisse" => new PagePaiements(),
            "Factures & reçus" => new PageFacturesRecus(),
            "Dépenses" => new PageDepenses(),
            "Rapports" => new PageRapports(),
            "Utilisateurs" => new PageUtilisateurs(),
            "Paramètres & base" => new PageParametresBase(),
            _ => MessageModuleAVenir(texte),
        };
    }

    // Petite page provisoire si un module n'existe pas encore.
    private static TextBlock MessageModuleAVenir(string texte)
    {
        return new TextBlock
        {
            Text = $"Le module « {texte} » n'est pas disponible.",
            Foreground = (Brush)Application.Current.Resources["TexteSecondaire"],
            FontSize = 14,
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center,
        };
    }

    // Change la photo de profil de l'utilisateur connecté.
    private async void ChangerPhoto_Click(object sender, RoutedEventArgs e)
    {
        var photo = OutilsPhoto.ChoisirPhoto(this);

        if (photo is null)
        {
            return;
        }

        try
        {
            await _utilisateurs.EnregistrerPhotoAsync(_utilisateur.Id, photo);

            _utilisateur.Photo = photo;
            AvatarUtilisateur.Photo = OutilsPhoto.VersImage(photo);
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                "Impossible d'enregistrer la photo.\n\n" + ex.Message,
                "TravelAPP",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }

    // "Changer d'utilisateur" = retour à l'écran de connexion.
    // On ne peut pas changer de rôle sans saisir un mot de passe.
    private void ChangerUtilisateur_Click(object sender, RoutedEventArgs e)
    {
        var session = App.Hote.Services.GetRequiredService<SessionUtilisateur>();
        session.Utilisateur = null;

        var connexion = new FenetreConnexion();
        connexion.Show();

        // La fenêtre de connexion devient la fenêtre principale de l'application.
        Application.Current.MainWindow = connexion;

        Close();
    }
}
