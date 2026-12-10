using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Extensions.DependencyInjection;
using TravelApp.App.Services;
using TravelApp.Core.Modeles;
using TravelApp.Core.Services;

namespace TravelApp.App.Vues;

// La page Utilisateurs (réservée à l'administrateur) :
// création de comptes, rôles, mots de passe et photos.
public partial class PageUtilisateurs : UserControl
{
    private readonly ServiceUtilisateurs _service;

    private List<Utilisateur> _tous = new();

    public PageUtilisateurs()
    {
        InitializeComponent();

        _service = App.Hote.Services.GetRequiredService<ServiceUtilisateurs>();
        Loaded += async (_, _) => await ChargerAsync();
    }

    private Utilisateur? Selection => Liste.SelectedItem as Utilisateur;

    private async Task ChargerAsync(int? idASelectionner = null)
    {
        TexteErreur.Text = "";

        try
        {
            _tous = await _service.ListerAsync();
            Filtrer(idASelectionner);
        }
        catch (Exception ex)
        {
            TexteErreur.Text = "Impossible de charger les utilisateurs : " + ex.Message;
        }
    }

    private void Filtrer(int? idASelectionner = null)
    {
        var texte = ChampRecherche.Text.Trim();

        var liste = string.IsNullOrEmpty(texte)
            ? _tous
            : _tous.Where(u =>
                    u.NomComplet.Contains(texte, StringComparison.OrdinalIgnoreCase) ||
                    u.Login.Contains(texte, StringComparison.OrdinalIgnoreCase) ||
                    (u.Role?.Nom ?? "").Contains(texte, StringComparison.OrdinalIgnoreCase))
                .ToList();

        Liste.ItemsSource = liste;
        TexteNombre.Text = $"{liste.Count} utilisateur(s)";

        if (idASelectionner is not null)
        {
            Liste.SelectedItem = liste.FirstOrDefault(u => u.Id == idASelectionner);
        }

        MettreAJourBoutons();
    }

    private void Recherche_TextChanged(object sender, TextChangedEventArgs e)
    {
        Filtrer();
    }

    private void Liste_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        MettreAJourBoutons();
    }

    private void MettreAJourBoutons()
    {
        var utilisateur = Selection;
        var actif = utilisateur is not null;

        BoutonModifier.IsEnabled = actif;
        BoutonPhoto.IsEnabled = actif;
        BoutonActif.IsEnabled = actif;
        BoutonSupprimer.IsEnabled = actif;
        BoutonActif.Content = utilisateur is { Actif: false } ? "Réactiver" : "Désactiver";
    }

    private async void Nouveau_Click(object sender, RoutedEventArgs e)
    {
        var fenetre = new FenetreUtilisateur { Owner = Window.GetWindow(this) };

        if (fenetre.ShowDialog() == true)
        {
            await ChargerAsync();
        }
    }

    private async void Modifier_Click(object sender, RoutedEventArgs e)
    {
        if (Selection is null)
        {
            return;
        }

        var id = Selection.Id;
        var fenetre = new FenetreUtilisateur(Selection) { Owner = Window.GetWindow(this) };

        if (fenetre.ShowDialog() == true)
        {
            await ChargerAsync(id);
        }
    }

    private async void Photo_Click(object sender, RoutedEventArgs e)
    {
        if (Selection is null)
        {
            return;
        }

        var photo = OutilsPhoto.ChoisirPhoto(Window.GetWindow(this)!);

        if (photo is null)
        {
            return;
        }

        try
        {
            var id = Selection.Id;
            await _service.EnregistrerPhotoAsync(id, photo);
            await ChargerAsync(id);
        }
        catch (Exception ex)
        {
            TexteErreur.Text = ex.Message;
        }
    }

    private async void Actif_Click(object sender, RoutedEventArgs e)
    {
        if (Selection is null)
        {
            return;
        }

        var utilisateur = Selection;
        var action = utilisateur.Actif ? "désactiver" : "réactiver";

        var reponse = MessageBox.Show(
            $"Voulez-vous {action} le compte de {utilisateur.NomComplet} ?",
            "TravelAPP",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        if (reponse != MessageBoxResult.Yes)
        {
            return;
        }

        try
        {
            await _service.ModifierAsync(
                utilisateur.Id,
                utilisateur.Nom,
                utilisateur.Prenom,
                utilisateur.RoleId,
                !utilisateur.Actif);

            await ChargerAsync(utilisateur.Id);
        }
        catch (Exception ex)
        {
            TexteErreur.Text = ex.Message;
        }
    }

    private async void Supprimer_Click(object sender, RoutedEventArgs e)
    {
        if (Selection is null)
        {
            return;
        }

        var utilisateur = Selection;

        var reponse = MessageBox.Show(
            $"Supprimer définitivement le compte de {utilisateur.NomComplet} ({utilisateur.Login}) ?\n" +
            "Ses réservations, paiements et journaux resteront, mais ne seront plus liés à ce compte.",
            "TravelAPP",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);

        if (reponse != MessageBoxResult.Yes)
        {
            return;
        }

        try
        {
            await _service.SupprimerAsync(utilisateur.Id);
            await ChargerAsync();
        }
        catch (Exception ex)
        {
            TexteErreur.Text = ex.Message;
        }
    }

    private void Liste_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (Selection is not null)
        {
            Modifier_Click(sender, e);
        }
    }
}
