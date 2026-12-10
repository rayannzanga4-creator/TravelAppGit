using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Extensions.DependencyInjection;
using TravelApp.App.Services;
using TravelApp.Core.Modeles;
using TravelApp.Core.Services;

namespace TravelApp.App.Vues;

// La page Clients : recherche, création, modification et photos.
public partial class PageClients : UserControl
{
    private readonly ServiceClients _service;

    // Empêche deux chargements en même temps. Si une frappe arrive
    // pendant la requête, on recharge une fois celle-ci terminée.
    private bool _chargementEnCours;
    private bool _rechargerApres;

    public PageClients()
    {
        InitializeComponent();

        _service = App.Hote.Services.GetRequiredService<ServiceClients>();
        Loaded += async (_, _) => await ChargerAsync();
    }

    private Client? Selection => Liste.SelectedItem as Client;

    private async Task ChargerAsync(int? idASelectionner = null)
    {
        if (_chargementEnCours)
        {
            _rechargerApres = true;
            return;
        }

        _chargementEnCours = true;

        try
        {
            do
            {
                _rechargerApres = false;
                await ChargerUneFoisAsync(idASelectionner);
            }
            while (_rechargerApres);
        }
        finally
        {
            _chargementEnCours = false;
        }
    }

    private async Task ChargerUneFoisAsync(int? idASelectionner)
    {
        TexteErreur.Text = "";
        var texte = ChampRecherche.Text;

        try
        {
            var clients = await _service.ListerAsync(texte);

            // Une frappe plus récente a eu lieu pendant le chargement :
            // on relance avec le texte à jour au lieu d'afficher un résultat périmé.
            if (ChampRecherche.Text != texte)
            {
                _rechargerApres = true;
                return;
            }

            Liste.ItemsSource = clients;
            TexteNombre.Text = $"{clients.Count} client(s)";

            if (idASelectionner is not null)
            {
                Liste.SelectedItem = clients.FirstOrDefault(c => c.Id == idASelectionner);
            }

            MettreAJourBoutons();
        }
        catch (Exception ex)
        {
            TexteErreur.Text = "Impossible de charger les clients : " + ex.Message;
        }
    }

    private async void Recherche_TextChanged(object sender, TextChangedEventArgs e)
    {
        await ChargerAsync();
    }

    private void Liste_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        MettreAJourBoutons();
    }

    private void MettreAJourBoutons()
    {
        var client = Selection;
        var actif = client is not null;

        BoutonModifier.IsEnabled = actif;
        BoutonPhoto.IsEnabled = actif;
        BoutonActif.IsEnabled = actif;
        BoutonSupprimer.IsEnabled = actif;
        BoutonActif.Content = client is { Actif: false } ? "Réactiver" : "Désactiver";
    }

    private async void Nouveau_Click(object sender, RoutedEventArgs e)
    {
        var fenetre = new FenetreClient { Owner = Window.GetWindow(this) };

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
        var fenetre = new FenetreClient(Selection) { Owner = Window.GetWindow(this) };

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

        var client = Selection;
        var action = client.Actif ? "désactiver" : "réactiver";

        var reponse = MessageBox.Show(
            $"Voulez-vous {action} {client.NomComplet} ?",
            "TravelAPP",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        if (reponse != MessageBoxResult.Yes)
        {
            return;
        }

        try
        {
            await _service.ChangerActifAsync(client.Id, !client.Actif);
            await ChargerAsync(client.Id);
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

        var client = Selection;

        var reponse = MessageBox.Show(
            $"Supprimer définitivement le client {client.NomComplet} ?\n" +
            "C'est impossible si le client a des réservations : il faudra alors le désactiver.",
            "TravelAPP",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);

        if (reponse != MessageBoxResult.Yes)
        {
            return;
        }

        try
        {
            await _service.SupprimerAsync(client.Id);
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
