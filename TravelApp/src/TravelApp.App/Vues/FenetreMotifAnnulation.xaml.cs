using System.Windows;

namespace TravelApp.App.Vues;

// Petite fenêtre pour saisir le motif d'annulation d'une réservation.
public partial class FenetreMotifAnnulation : Window
{
    public string Motif { get; private set; } = "";

    public FenetreMotifAnnulation(string reference)
    {
        InitializeComponent();
        TexteReference.Text = $"Réservation {reference}";
    }

    private void Confirmer_Click(object sender, RoutedEventArgs e)
    {
        Motif = ChampMotif.Text;
        DialogResult = true;
    }

    private void Annuler_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }
}
