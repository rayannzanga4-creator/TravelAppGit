using System.Windows;
using System.Windows.Controls;
using Microsoft.Extensions.DependencyInjection;
using TravelApp.App.Services;
using TravelApp.Core.Modeles;
using TravelApp.Core.Services;

namespace TravelApp.App.Vues;

// La page Factures & reçus : historique et impression des documents.
public partial class PageFacturesRecus : UserControl
{
    private readonly ServicePaiements _service;
    private readonly ServiceAdministration _administration;

    public PageFacturesRecus()
    {
        InitializeComponent();

        _service = App.Hote.Services.GetRequiredService<ServicePaiements>();
        _administration = App.Hote.Services.GetRequiredService<ServiceAdministration>();

        Loaded += async (_, _) => await ChargerAsync();
    }

    private Facture? FactureSelectionnee => ListeFactures.SelectedItem as Facture;

    private Recu? RecuSelectionne => ListeRecus.SelectedItem as Recu;

    private async Task ChargerAsync()
    {
        TexteErreur.Text = "";

        try
        {
            var factures = await _service.ListerFacturesAsync();
            var recus = await _service.ListerRecusAsync();

            ListeFactures.ItemsSource = factures;
            ListeRecus.ItemsSource = recus;

            TexteNombreFactures.Text = $"{factures.Count} facture(s)";
            TexteNombreRecus.Text = $"{recus.Count} reçu(s)";

            MettreAJourBoutons();
        }
        catch (Exception ex)
        {
            TexteErreur.Text = "Impossible de charger les documents : " + ex.Message;
        }
    }

    private void Factures_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        MettreAJourBoutons();
    }

    private void Recus_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        MettreAJourBoutons();
    }

    private void MettreAJourBoutons()
    {
        BoutonFacture.IsEnabled = FactureSelectionnee is not null;
        BoutonRecu.IsEnabled = RecuSelectionne is not null;
    }

    private async void Facture_Click(object sender, RoutedEventArgs e)
    {
        if (FactureSelectionnee is null)
        {
            return;
        }

        try
        {
            TexteErreur.Text = "Préparation de la facture PDF…";

            var complete = await _service.ObtenirFactureAsync(FactureSelectionnee.Id);

            if (complete is null)
            {
                TexteErreur.Text = "Facture introuvable.";
                return;
            }

            var nomAgence = await _administration.NomAgenceAsync();
            var html = GenerateurDocuments.Facture(complete, nomAgence);

            await ImpressionPdf.ImprimerAsync(html, "Facture-" + complete.Numero);
            TexteErreur.Text = "";
        }
        catch (Exception ex)
        {
            TexteErreur.Text = "Impossible de créer la facture : " + ex.Message;
        }
    }

    private async void Recu_Click(object sender, RoutedEventArgs e)
    {
        if (RecuSelectionne is null)
        {
            return;
        }

        try
        {
            TexteErreur.Text = "Préparation du reçu PDF…";

            var complete = await _service.ObtenirRecuAsync(RecuSelectionne.Id);

            if (complete is null)
            {
                TexteErreur.Text = "Reçu introuvable.";
                return;
            }

            var nomAgence = await _administration.NomAgenceAsync();
            var html = GenerateurDocuments.RecuDocument(complete, nomAgence);

            await ImpressionPdf.ImprimerAsync(html, "Recu-" + complete.Numero);
            TexteErreur.Text = "";
        }
        catch (Exception ex)
        {
            TexteErreur.Text = "Impossible de créer le reçu : " + ex.Message;
        }
    }
}
