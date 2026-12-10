using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using TravelApp.App.Services;
using TravelApp.Core.Modeles;
using TravelApp.Core.Services;

namespace TravelApp.App.Vues;

// Fenêtre pour créer ou modifier un compte utilisateur.
public partial class FenetreUtilisateur : Window
{
    private readonly ServiceUtilisateurs _service;
    private readonly Utilisateur? _utilisateur;

    private byte[]? _photo;
    private bool _photoModifiee;

    public bool Enregistre { get; private set; }

    public FenetreUtilisateur(Utilisateur? utilisateur = null)
    {
        InitializeComponent();

        _service = App.Hote.Services.GetRequiredService<ServiceUtilisateurs>();
        _utilisateur = utilisateur;

        Titre.Text = utilisateur is null ? "Nouvel utilisateur" : "Modifier l'utilisateur";

        if (utilisateur is not null)
        {
            ChampNom.Text = utilisateur.Nom;
            ChampPrenom.Text = utilisateur.Prenom;
            ChampLogin.Text = utilisateur.Login;
            ChampLogin.IsReadOnly = true;
            ChampLogin.Opacity = 0.6;
            CaseActif.IsChecked = utilisateur.Actif;
            EtiquetteMotDePasse.Text = "Nouveau mot de passe (facultatif)";
            _photo = utilisateur.Photo;
        }
        else
        {
            CaseActif.IsChecked = true;
            CaseActif.IsEnabled = false;
            EtiquetteMotDePasse.Text = "Mot de passe (6 caractères minimum)";
        }

        ChampNom.TextChanged += (_, _) => MettreAJourApercu();
        ChampPrenom.TextChanged += (_, _) => MettreAJourApercu();

        MettreAJourApercu();

        Loaded += async (_, _) => await ChargerRolesAsync();
    }

    private async Task ChargerRolesAsync()
    {
        try
        {
            var roles = await _service.ListerRolesAsync();
            ComboRole.ItemsSource = roles;

            if (_utilisateur is not null)
            {
                ComboRole.SelectedItem = roles.FirstOrDefault(r => r.Id == _utilisateur.RoleId);
            }
        }
        catch (Exception ex)
        {
            TexteErreur.Text = "Impossible de charger les rôles : " + ex.Message;
        }
    }

    private void MettreAJourApercu()
    {
        var prenom = ChampPrenom.Text.Trim();
        var nom = ChampNom.Text.Trim();

        AvatarApercu.Photo = OutilsPhoto.VersImage(_photo);
        AvatarApercu.Initiales =
            (prenom.Length > 0 ? prenom[..1] : "") +
            (nom.Length > 0 ? nom[..1] : "");
    }

    private void ChoisirPhoto_Click(object sender, RoutedEventArgs e)
    {
        var photo = OutilsPhoto.ChoisirPhoto(this);

        if (photo is null)
        {
            return;
        }

        _photo = photo;
        _photoModifiee = true;
        MettreAJourApercu();
    }

    private void RetirerPhoto_Click(object sender, RoutedEventArgs e)
    {
        _photo = null;
        _photoModifiee = true;
        MettreAJourApercu();
    }

    private async void Enregistrer_Click(object sender, RoutedEventArgs e)
    {
        TexteErreur.Text = "";

        if (ComboRole.SelectedItem is not Role role)
        {
            TexteErreur.Text = "Choisissez un rôle.";
            return;
        }

        var motDePasse = ChampMotDePasse.Password;

        if (_utilisateur is null && motDePasse.Length == 0)
        {
            TexteErreur.Text = "Le mot de passe est obligatoire.";
            return;
        }

        BoutonEnregistrer.IsEnabled = false;

        try
        {
            if (_utilisateur is null)
            {
                await _service.AjouterAsync(
                    ChampNom.Text,
                    ChampPrenom.Text,
                    ChampLogin.Text,
                    motDePasse,
                    role.Id,
                    _photo);
            }
            else
            {
                var actif = CaseActif.IsChecked == true;

                await _service.ModifierAsync(
                    _utilisateur.Id,
                    ChampNom.Text,
                    ChampPrenom.Text,
                    role.Id,
                    actif,
                    string.IsNullOrEmpty(motDePasse) ? null : motDePasse);

                if (_photoModifiee)
                {
                    await _service.EnregistrerPhotoAsync(_utilisateur.Id, _photo);
                }
            }

            Enregistre = true;
            DialogResult = true;
        }
        catch (Exception ex)
        {
            TexteErreur.Text = ex.Message;
        }
        finally
        {
            BoutonEnregistrer.IsEnabled = true;
        }
    }

    private void Annuler_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }
}
