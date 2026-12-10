using System.Globalization;
using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using TravelApp.Core.Modeles;
using TravelApp.Core.Services;

namespace TravelApp.App.Vues;

// Fenêtre pour encaisser un paiement ou enregistrer un remboursement.
public partial class FenetrePaiement : Window
{
    private static readonly string[] Modes =
    {
        "Espèces",
        "Mobile Money",
        "Virement",
        "Chèque",
    };

    private readonly ServicePaiements _service;
    private readonly Reservation _reservation;

    public Paiement? PaiementEnregistre { get; private set; }

    public FenetrePaiement(Reservation reservation)
    {
        InitializeComponent();

        _service = App.Hote.Services.GetRequiredService<ServicePaiements>();
        _reservation = reservation;

        TexteReservation.Text =
            $"{reservation.Reference} — {reservation.Client.NomComplet} — {reservation.Trajet}";

        TextePaye.Text = reservation.MontantPaye.ToString("N0") + " FCFA";
        TexteReste.Text = reservation.Solde.ToString("N0") + " FCFA";

        ComboType.ItemsSource = new[]
        {
            Constantes.Paiement,
            Constantes.Remboursement,
        };
        ComboType.SelectedIndex = 0;

        ComboMode.ItemsSource = Modes;
        ComboMode.SelectedIndex = 0;
    }

    private async void Enregistrer_Click(object sender, RoutedEventArgs e)
    {
        TexteErreur.Text = "";

        var texte = ChampMontant.Text.Trim().Replace(" ", "");

        if (!decimal.TryParse(texte, NumberStyles.Number, CultureInfo.CurrentCulture, out var montant))
        {
            TexteErreur.Text = "Saisissez un montant valide.";
            return;
        }

        var type = ComboType.SelectedItem as string ?? Constantes.Paiement;
        var mode = ComboMode.SelectedItem as string ?? "Espèces";

        BoutonEnregistrer.IsEnabled = false;

        try
        {
            PaiementEnregistre = await _service.EnregistrerAsync(
                _reservation.Id,
                montant,
                mode,
                type,
                ChampReference.Text);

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
