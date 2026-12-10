using System.Globalization;
using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using TravelApp.Core.Services;

namespace TravelApp.App.Vues;

// Fenêtre pour enregistrer une dépense de l'agence.
public partial class FenetreDepense : Window
{
    private static readonly string[] Categories =
    {
        "Carburant",
        "Salaires",
        "Loyer",
        "Entretien",
        "Fournitures",
        "Divers",
    };

    private readonly ServicePaiements _service;

    public FenetreDepense()
    {
        InitializeComponent();

        _service = App.Hote.Services.GetRequiredService<ServicePaiements>();

        ChampDate.SelectedDate = DateTime.Today;
        ChampCategorie.ItemsSource = Categories;
        ChampCategorie.SelectedIndex = 0;
    }

    private async void Enregistrer_Click(object sender, RoutedEventArgs e)
    {
        TexteErreur.Text = "";

        if (ChampDate.SelectedDate is null)
        {
            TexteErreur.Text = "Choisissez une date.";
            return;
        }

        var texte = ChampMontant.Text.Trim().Replace(" ", "");

        if (!decimal.TryParse(texte, NumberStyles.Number, CultureInfo.CurrentCulture, out var montant))
        {
            TexteErreur.Text = "Saisissez un montant valide.";
            return;
        }

        BoutonEnregistrer.IsEnabled = false;

        try
        {
            await _service.AjouterDepenseAsync(
                ChampDate.SelectedDate.Value,
                ChampLibelle.Text,
                ChampCategorie.Text,
                montant);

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
