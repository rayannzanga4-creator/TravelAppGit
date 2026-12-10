using System.Windows;
using System.Windows.Threading;
using OpenCvSharp;
using OpenCvSharp.WpfExtensions;

namespace TravelApp.App.Vues;

// Fenêtre qui filme la pièce d'identité avec la webcam.
// Déroulement : l'agent montre le recto, le capture, retourne la pièce,
// capture le verso, puis clique sur « Terminer ».
public partial class FenetreCapturePiece : System.Windows.Window
{
    // Minuterie qui rafraîchit l'image de la caméra dans la fenêtre.
    private readonly DispatcherTimer _minuterie =
        new() { Interval = TimeSpan.FromMilliseconds(70) };

    private VideoCapture? _camera;

    // Les deux photos capturées (JPEG), lues par la fenêtre du client.
    public byte[]? RectoCapture { get; private set; }
    public byte[]? VersoCapture { get; private set; }

    public FenetreCapturePiece()
    {
        InitializeComponent();

        Loaded += (_, _) => OuvrirCamera();
        Closing += (_, _) => FermerCamera();
        _minuterie.Tick += (_, _) => LireImage();
    }

    private void OuvrirCamera()
    {
        try
        {
            // Caméra numéro 0 (la webcam principale), via DirectShow.
            _camera = new VideoCapture(0, VideoCaptureAPIs.DSHOW);

            if (!_camera.IsOpened())
            {
                AfficherErreurCamera();
                return;
            }

            TexteCamera.Visibility = Visibility.Collapsed;
            BoutonRecto.IsEnabled = true;
            _minuterie.Start();
        }
        catch (Exception ex)
        {
            TexteErreur.Text = "Impossible d'ouvrir la caméra : " + ex.Message;
            AfficherErreurCamera();
        }
    }

    // Sans caméra, on prévient l'agent : il peut saisir le numéro
    // manuellement et filmer la pièce plus tard.
    private void AfficherErreurCamera()
    {
        TexteCamera.Text =
            "Aucune webcam accessible.\n\n" +
            "Vous pouvez saisir le numéro de pièce manuellement " +
            "et filmer la pièce plus tard.";
        TexteCamera.Visibility = Visibility.Visible;
        BoutonRecto.IsEnabled = false;
        BoutonVerso.IsEnabled = false;
        BoutonRecommencer.IsEnabled = false;
        BoutonTerminer.IsEnabled = false;
    }

    // Lit une image de la caméra et l'affiche (appelée ~14 fois par seconde).
    private void LireImage()
    {
        if (_camera is null || !_camera.IsOpened())
        {
            return;
        }

        try
        {
            using var image = new Mat();

            if (!_camera.Read(image) || image.Empty())
            {
                return;
            }

            Apercu.Source = image.ToBitmapSource();
        }
        catch (Exception ex)
        {
            _minuterie.Stop();
            TexteErreur.Text = "La caméra s'est arrêtée : " + ex.Message;
        }
    }

    // Prend l'image affichée à cet instant et la convertit en JPEG.
    private byte[]? CapturerImage()
    {
        if (_camera is null || !_camera.IsOpened())
        {
            return null;
        }

        using var image = new Mat();

        if (!_camera.Read(image) || image.Empty())
        {
            TexteErreur.Text = "Impossible de lire l'image de la caméra. Réessayez.";
            return null;
        }

        Cv2.ImEncode(".jpg", image, out var donnees,
            new ImageEncodingParam(ImwriteFlags.JpegQuality, 85));

        return donnees;
    }

    private void CapturerRecto_Click(object sender, RoutedEventArgs e)
    {
        TexteErreur.Text = "";
        var donnees = CapturerImage();

        if (donnees is null)
        {
            return;
        }

        RectoCapture = donnees;
        Instruction.Text =
            "Recto capturé. Vérifiez qu'il est net, puis retournez la pièce : " +
            "montrez le VERSO à la caméra et cliquez sur « Capturer le verso ».";
        BoutonRecto.IsEnabled = false;
        BoutonVerso.IsEnabled = true;
        BoutonRecommencer.IsEnabled = true;
    }

    private void CapturerVerso_Click(object sender, RoutedEventArgs e)
    {
        TexteErreur.Text = "";
        var donnees = CapturerImage();

        if (donnees is null)
        {
            return;
        }

        VersoCapture = donnees;
        Instruction.Text =
            "Les deux faces sont capturées. Cliquez sur « Terminer » " +
            "pour les joindre au dossier du client.";
        BoutonVerso.IsEnabled = false;
        BoutonTerminer.IsEnabled = true;
    }

    // Efface les captures et recommence depuis le recto.
    private void Recommencer_Click(object sender, RoutedEventArgs e)
    {
        RectoCapture = null;
        VersoCapture = null;
        TexteErreur.Text = "";
        Instruction.Text =
            "Montrez le RECTO de la pièce à la caméra, puis cliquez sur « Capturer le recto ».";
        BoutonRecto.IsEnabled = true;
        BoutonVerso.IsEnabled = false;
        BoutonRecommencer.IsEnabled = false;
        BoutonTerminer.IsEnabled = false;
    }

    private void Terminer_Click(object sender, RoutedEventArgs e)
    {
        if (RectoCapture is null)
        {
            return;
        }

        DialogResult = true;
    }

    private void Annuler_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }

    private void FermerCamera()
    {
        _minuterie.Stop();

        if (_camera is not null)
        {
            _camera.Release();
            _camera.Dispose();
            _camera = null;
        }
    }
}
