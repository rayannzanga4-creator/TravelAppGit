using System.Windows;
using System.Windows.Controls;
using Microsoft.Extensions.DependencyInjection;
using TravelApp.Core.Services;

namespace TravelApp.App.Vues;

// La page Rapports : recettes, dépenses et solde sur une période choisie.
public partial class PageRapports : UserControl
{
    private readonly ServicePaiements _service;

    public PageRapports()
    {
        InitializeComponent();

        _service = App.Hote.Services.GetRequiredService<ServicePaiements>();

        var aujourdHui = DateTime.Today;
        ChampDebut.SelectedDate = new DateTime(aujourdHui.Year, aujourdHui.Month, 1);
        ChampFin.SelectedDate = aujourdHui;

        Loaded += async (_, _) => await CalculerAsync();
    }

    private async void Calculer_Click(object sender, RoutedEventArgs e)
    {
        await CalculerAsync();
    }

    private async Task CalculerAsync()
    {
        TexteErreur.Text = "";

        if (ChampDebut.SelectedDate is null || ChampFin.SelectedDate is null)
        {
            TexteErreur.Text = "Choisissez les deux dates de la période.";
            return;
        }

        if (ChampFin.SelectedDate < ChampDebut.SelectedDate)
        {
            TexteErreur.Text = "La date de fin doit être après la date de début.";
            return;
        }

        try
        {
            var synthese = await _service.CalculerSyntheseAsync(
                ChampDebut.SelectedDate.Value,
                ChampFin.SelectedDate.Value);

            TexteRecettes.Text = synthese.Recettes.ToString("N0") + " FCFA";
            TexteDepenses.Text = synthese.Depenses.ToString("N0") + " FCFA";
            TexteSolde.Text = synthese.Solde.ToString("N0") + " FCFA";

            TexteOperations.Text = $"{synthese.NombrePaiements} paiement(s) / remboursement(s)";
            TexteReservations.Text = $"{synthese.NombreReservations} réservation(s)";
        }
        catch (Exception ex)
        {
            TexteErreur.Text = "Impossible de calculer le rapport : " + ex.Message;
        }
    }
}
