using System.Windows;
using System.Windows.Controls;
using Microsoft.Extensions.DependencyInjection;
using TravelApp.Core.Modeles;
using TravelApp.Core.Services;

namespace TravelApp.App.Vues;

// La page Dépenses : liste des sorties d'argent de l'agence.
public partial class PageDepenses : UserControl
{
    private readonly ServicePaiements _service;

    public PageDepenses()
    {
        InitializeComponent();

        _service = App.Hote.Services.GetRequiredService<ServicePaiements>();
        Loaded += async (_, _) => await ChargerAsync();
    }

    private Depense? Selection => Liste.SelectedItem as Depense;

    private async Task ChargerAsync()
    {
        TexteErreur.Text = "";

        try
        {
            var depenses = await _service.ListerDepensesAsync();

            Liste.ItemsSource = depenses;
            TexteNombre.Text = $"{depenses.Count} dépense(s)";
            TexteTotal.Text = "Total : " + depenses.Sum(d => d.Montant).ToString("N0") + " FCFA";

            MettreAJourBoutons();
        }
        catch (Exception ex)
        {
            TexteErreur.Text = "Impossible de charger les dépenses : " + ex.Message;
        }
    }

    private void Liste_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        MettreAJourBoutons();
    }

    private void MettreAJourBoutons()
    {
        BoutonSupprimer.IsEnabled = Selection is not null;
    }

    private async void Nouvelle_Click(object sender, RoutedEventArgs e)
    {
        var fenetre = new FenetreDepense { Owner = Window.GetWindow(this) };

        if (fenetre.ShowDialog() == true)
        {
            await ChargerAsync();
        }
    }

    private async void Supprimer_Click(object sender, RoutedEventArgs e)
    {
        if (Selection is null)
        {
            return;
        }

        var depense = Selection;

        var reponse = MessageBox.Show(
            $"Supprimer la dépense « {depense.Libelle} » ({depense.Montant:N0} FCFA) ?",
            "TravelAPP",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);

        if (reponse != MessageBoxResult.Yes)
        {
            return;
        }

        try
        {
            await _service.SupprimerDepenseAsync(depense.Id);
            await ChargerAsync();
        }
        catch (Exception ex)
        {
            TexteErreur.Text = ex.Message;
        }
    }
}
