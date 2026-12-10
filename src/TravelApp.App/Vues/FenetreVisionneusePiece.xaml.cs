using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace TravelApp.App.Vues;

// Fenêtre pour regarder une photo de pièce d'identité en grand, avec zoom.
public partial class FenetreVisionneusePiece : Window
{
    // Limites du zoom : on ne descend pas sous 25 % et on ne monte pas au-delà de 600 %.
    private const double ZoomMinimum = 0.25;
    private const double ZoomMaximum = 6.0;

    private double _zoom = 1.0;

    public FenetreVisionneusePiece(ImageSource image, string face)
    {
        InitializeComponent();

        Title = $"Pièce d'identité — {face}";
        Titre.Text = $"Pièce d'identité — {face}";
        ImagePiece.Source = image;

        // Au premier affichage, on ajuste le zoom pour que toute la photo soit visible.
        Loaded += (_, _) => AjusterÀLaFenetre();
    }

    private void Zoomer_Click(object sender, RoutedEventArgs e)
    {
        ChangerZoom(1.25);
    }

    private void Dezoomer_Click(object sender, RoutedEventArgs e)
    {
        ChangerZoom(1 / 1.25);
    }

    private void ZoneDefilement_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        // Molette vers le haut = zoomer, vers le bas = dézoomer.
        ChangerZoom(e.Delta > 0 ? 1.15 : 1 / 1.15);
        e.Handled = true;
    }

    private void Ajuster_Click(object sender, RoutedEventArgs e)
    {
        AjusterÀLaFenetre();
    }

    private void Fermer_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }

    // Calcule le zoom qui fait entrer toute la photo dans la zone visible.
    private void AjusterÀLaFenetre()
    {
        if (ImagePiece.Source is not BitmapSource image)
        {
            return;
        }

        var facteurLargeur = ZoneDefilement.ViewportWidth / image.PixelWidth;
        var facteurHauteur = ZoneDefilement.ViewportHeight / image.PixelHeight;
        _zoom = Math.Min(facteurLargeur, facteurHauteur) * 0.98;

        MettreAJourZoom();
    }

    private void ChangerZoom(double facteur)
    {
        _zoom = Math.Clamp(_zoom * facteur, ZoomMinimum, ZoomMaximum);
        MettreAJourZoom();
    }

    private void MettreAJourZoom()
    {
        // Le LayoutTransform agrandit l'image et les barres de défilement s'adaptent.
        Echelle.ScaleX = _zoom;
        Echelle.ScaleY = _zoom;
        TexteZoom.Text = $"{_zoom * 100:0} %";
    }
}
