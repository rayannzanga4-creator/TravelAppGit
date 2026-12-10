using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using System.Windows;
using TravelApp.App.Vues;
using TravelApp.Core.Services;

namespace TravelApp.App.ViewModels;

// Le ViewModel de l'écran de connexion :
// il contient les valeurs saisies et l'action du bouton.
public partial class VueModeleConnexion : ObservableObject
{
    private readonly ServiceAuthentification _service;
    private readonly Window _fenetre;

    // Valeurs liées à la fenêtre (elles se mettent à jour automatiquement).
    [ObservableProperty]
    private string login = "";

    [ObservableProperty]
    private string motDePasse = "";

    [ObservableProperty]
    private string messageErreur = "";

    [ObservableProperty]
    private bool enCours;

    // Permet de désactiver le bouton pendant la vérification.
    public bool EstPret => !EnCours;

    public VueModeleConnexion(ServiceAuthentification service, Window fenetre)
    {
        _service = service;
        _fenetre = fenetre;
    }

    // Appelé automatiquement quand EnCours change : on prévient la vue
    // que EstPret a aussi changé.
    partial void OnEnCoursChanged(bool value)
    {
        OnPropertyChanged(nameof(EstPret));
    }

    // Action exécutée quand on clique sur "Se connecter".
    [RelayCommand]
    private async Task SeConnecterAsync()
    {
        MessageErreur = "";

        if (string.IsNullOrWhiteSpace(Login) || string.IsNullOrWhiteSpace(MotDePasse))
        {
            MessageErreur = "Saisissez votre login et votre mot de passe.";
            return;
        }

        EnCours = true;
        try
        {
            var utilisateur = await _service.ConnecterAsync(Login.Trim(), MotDePasse);

            if (utilisateur is null)
            {
                MessageErreur = "Login ou mot de passe incorrect, ou compte désactivé.";
                return;
            }

            // On retient l'utilisateur connecté pour toute la session.
            var session = App.Hote.Services.GetRequiredService<SessionUtilisateur>();
            session.Utilisateur = utilisateur;

            var journal = App.Hote.Services.GetRequiredService<ServiceJournal>();
            await journal.EnregistrerAsync(
                "Connexion", "Utilisateur", utilisateur.Id, utilisateur.Login);

            // Connexion réussie : on ouvre la fenêtre principale selon le rôle.
            var principale = new FenetrePrincipale(utilisateur);
            principale.Show();

            // On indique que c'est bien elle, la fenêtre principale, pour la suite.
            Application.Current.MainWindow = principale;

            _fenetre.Close();
        }
        catch (Exception ex)
        {
            MessageErreur = "Impossible de contacter la base : " + ex.Message;
        }
        finally
        {
            EnCours = false;
        }
    }
}
