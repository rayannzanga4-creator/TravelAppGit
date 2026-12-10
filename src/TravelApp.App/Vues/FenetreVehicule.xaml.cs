using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using TravelApp.Core.Modeles;
using TravelApp.Core.Services;

namespace TravelApp.App.Vues;

// Fenêtre pour créer ou modifier un véhicule.
public partial class FenetreVehicule : Window
{
    private static readonly string[] Statuts =
    {
        "Disponible",
        "En maintenance",
        "Hors service",
    };

    private readonly ServiceVehicules _service;
    private readonly Vehicule? _vehicule;

    public FenetreVehicule(Vehicule? vehicule = null)
    {
        InitializeComponent();

        _service = App.Hote.Services.GetRequiredService<ServiceVehicules>();
        _vehicule = vehicule;

        Titre.Text = vehicule is null ? "Nouveau véhicule" : "Modifier le véhicule";

        ComboStatut.ItemsSource = Statuts;

        if (vehicule is not null)
        {
            ChampImmatriculation.Text = vehicule.Immatriculation;
            ChampCapacite.Text = vehicule.Capacite.ToString();
            ComboStatut.SelectedItem = vehicule.Statut;
        }

        if (ComboStatut.SelectedItem is null)
        {
            ComboStatut.SelectedIndex = 0;
        }

        Loaded += async (_, _) => await ChargerTypesAsync();
    }

    private async Task ChargerTypesAsync()
    {
        try
        {
            var types = await _service.ListerTypesAsync();
            ComboType.ItemsSource = types;

            if (_vehicule is not null)
            {
                ComboType.SelectedItem = types.FirstOrDefault(t => t.Id == _vehicule.TypeTransportId);
            }
        }
        catch (Exception ex)
        {
            TexteErreur.Text = "Impossible de charger les types : " + ex.Message;
        }
    }

    private async void AjouterType_Click(object sender, RoutedEventArgs e)
    {
        TexteErreur.Text = "";

        var libelle = ChampNouveauType.Text.Trim();

        if (libelle.Length == 0)
        {
            TexteErreur.Text = "Tapez le nom du type à ajouter (exemple : Bus).";
            return;
        }

        BoutonAjouterType.IsEnabled = false;

        try
        {
            await _service.AjouterTypeAsync(libelle);
            ChampNouveauType.Text = "";

            // On recharge la liste puis on sélectionne le type tout juste créé.
            await ChargerTypesAsync();

            ComboType.SelectedItem = (ComboType.ItemsSource as List<TypeTransport>)?
                .FirstOrDefault(t => t.Libelle == libelle);
        }
        catch (Exception ex)
        {
            TexteErreur.Text = ex.Message;
        }
        finally
        {
            BoutonAjouterType.IsEnabled = true;
        }
    }

    private async void Enregistrer_Click(object sender, RoutedEventArgs e)
    {
        TexteErreur.Text = "";

        if (ComboType.SelectedItem is not TypeTransport type)
        {
            TexteErreur.Text = "Choisissez un type de transport.";
            return;
        }

        if (!int.TryParse(ChampCapacite.Text.Trim(), out var capacite) || capacite <= 0)
        {
            TexteErreur.Text = "La capacité doit être un nombre supérieur à zéro.";
            return;
        }

        var statut = ComboStatut.SelectedItem as string ?? "Disponible";

        BoutonEnregistrer.IsEnabled = false;

        try
        {
            if (_vehicule is null)
            {
                await _service.AjouterAsync(
                    type.Id,
                    ChampImmatriculation.Text,
                    capacite,
                    statut);
            }
            else
            {
                await _service.ModifierAsync(
                    _vehicule.Id,
                    type.Id,
                    ChampImmatriculation.Text,
                    capacite,
                    statut);
            }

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
