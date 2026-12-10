using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using TravelApp.App.ViewModels;
using TravelApp.Core.Services;

namespace TravelApp.App.Vues;

// Fenêtre de connexion : login + mot de passe.
// Le rôle n'est pas choisi ici : il vient du compte enregistré en base.
public partial class FenetreConnexion : Window
{
    private readonly VueModeleConnexion _vueModele;

    public FenetreConnexion()
    {
        InitializeComponent();

        // On récupère le service d'authentification enregistré au démarrage.
        var service = App.Hote.Services.GetRequiredService<ServiceAuthentification>();
        _vueModele = new VueModeleConnexion(service, this);
        DataContext = _vueModele;
    }

    // PasswordBox ne peut pas être lié directement en XAML :
    // on recopie donc le mot de passe dans le ViewModel à chaque frappe.
    private void ChampMotDePasse_PasswordChanged(object sender, RoutedEventArgs e)
    {
        _vueModele.MotDePasse = ChampMotDePasse.Password;
    }
}
