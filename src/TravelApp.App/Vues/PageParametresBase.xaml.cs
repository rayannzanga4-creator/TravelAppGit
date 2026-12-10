using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Extensions.DependencyInjection;
using TravelApp.Core.Modeles;
using TravelApp.Core.Services;

namespace TravelApp.App.Vues;

// La page Paramètres & base : réglages de l'agence, taille de la base,
// nombre d'enregistrements et journal des actions.
public partial class PageParametresBase : UserControl
{
    private readonly ServiceAdministration _administration;
    private readonly ServiceJournal _journal;

    public PageParametresBase()
    {
        InitializeComponent();

        _administration = App.Hote.Services.GetRequiredService<ServiceAdministration>();
        _journal = App.Hote.Services.GetRequiredService<ServiceJournal>();

        Loaded += async (_, _) => await ChargerAsync();
    }

    private async Task ChargerAsync()
    {
        TexteErreur.Text = "";

        try
        {
            ChampNomAgence.Text = await _administration.NomAgenceAsync();
            ChampQuota.Text = (await _administration.QuotaBaseMoAsync()).ToString("0.##");

            var taille = await _administration.TailleBaseMoAsync();
            var quota = await _administration.QuotaBaseMoAsync();

            TexteTaille.Text = taille.ToString("0.#") + " Mo utilisés";
            TexteQuotaInfo.Text =
                $"Quota autorisé : {quota:0.##} Mo — " +
                (taille <= quota ? "dans la limite" : "quota dépassé");

            ListeCompteurs.ItemsSource = await _administration.CompterLignesAsync();

            var journal = await _journal.ListerAsync(80);
            ListeJournal.ItemsSource = journal;
        }
        catch (Exception ex)
        {
            TexteErreur.Text = "Impossible de charger les paramètres : " + ex.Message;
        }
    }

    private async void EnregistrerNom_Click(object sender, RoutedEventArgs e)
    {
        TexteErreur.Text = "";

        try
        {
            await _administration.EnregistrerParametreAsync(
                Constantes.ParametreNomAgence,
                ChampNomAgence.Text);

            TexteErreur.Text = "Nom de l'agence enregistré.";
        }
        catch (Exception ex)
        {
            TexteErreur.Text = ex.Message;
        }
    }

    private async void EnregistrerQuota_Click(object sender, RoutedEventArgs e)
    {
        TexteErreur.Text = "";

        var texte = ChampQuota.Text.Trim().Replace(",", ".");

        if (!decimal.TryParse(texte, NumberStyles.Number, CultureInfo.InvariantCulture, out var quota) ||
            quota <= 0)
        {
            TexteErreur.Text = "Le quota doit être un nombre supérieur à zéro.";
            return;
        }

        try
        {
            await _administration.EnregistrerParametreAsync(
                Constantes.ParametreQuotaBaseMo,
                quota.ToString(CultureInfo.InvariantCulture));

            await ChargerAsync();
            TexteErreur.Text = "Quota enregistré.";
        }
        catch (Exception ex)
        {
            TexteErreur.Text = ex.Message;
        }
    }
}
