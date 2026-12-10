using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Extensions.DependencyInjection;
using TravelApp.App.Services;
using TravelApp.Core.Modeles;
using TravelApp.Core.Services;

namespace TravelApp.App.Vues;

// Fenêtre pour créer ou modifier un client.
public partial class FenetreClient : Window
{
    private readonly ServiceClients _service;
    private readonly Client? _client;

    private byte[]? _photo;
    private bool _photoModifiee;

    private byte[]? _pieceRecto;
    private byte[]? _pieceVerso;
    private bool _pieceModifiee;

    // Vrai si le client a bien été enregistré.
    public bool Enregistre { get; private set; }

    // Le client créé (utile pour le sélectionner ensuite dans une réservation).
    public Client? ClientEnregistre { get; private set; }

    public FenetreClient(Client? client = null)
    {
        InitializeComponent();

        _service = App.Hote.Services.GetRequiredService<ServiceClients>();
        _client = client;

        Titre.Text = client is null ? "Nouveau client" : "Modifier le client";

        if (client is not null)
        {
            ChampNom.Text = client.Nom;
            ChampPrenom.Text = client.Prenom;
            ChampTelephone.Text = client.Telephone;
            ChampEmail.Text = client.Email ?? "";
            ChampAdresse.Text = client.Adresse ?? "";
            ChampPiece.Text = client.NumeroPiece ?? "";
            _photo = client.Photo;
            _pieceRecto = client.PieceRecto;
            _pieceVerso = client.PieceVerso;

            if (client.PieceVerifieeLe is not null)
            {
                var agent = client.PieceVerifieePar?.NomComplet ?? "un agent supprimé";
                TextePiece.Text =
                    $"Pièce vérifiée le {client.PieceVerifieeLe:dd/MM/yyyy à HH:mm} par {agent}.";
            }
            else
            {
                TextePiece.Text =
                    "Aucune pièce filmée. Vous pouvez saisir le numéro manuellement.";
            }
        }
        else
        {
            TextePiece.Text =
                "Facultatif. Si une webcam est disponible, filmez la pièce pour la vérifier.";
        }

        ChampNom.TextChanged += (_, _) => MettreAJourApercu();
        ChampPrenom.TextChanged += (_, _) => MettreAJourApercu();

        MettreAJourApercu();
        MettreAJourApercuPiece();
    }

    private void MettreAJourApercuPiece()
    {
        ImageRecto.Source = OutilsPhoto.VersImage(_pieceRecto);
        ImageVerso.Source = OutilsPhoto.VersImage(_pieceVerso);
        TexteRecto.Visibility = _pieceRecto is null ? Visibility.Visible : Visibility.Collapsed;
        TexteVerso.Visibility = _pieceVerso is null ? Visibility.Visible : Visibility.Collapsed;
        BoutonRetirerPiece.IsEnabled = _pieceRecto is not null || _pieceVerso is not null;
    }

    private void FilmerPiece_Click(object sender, RoutedEventArgs e)
    {
        var fenetre = new FenetreCapturePiece { Owner = this };

        if (fenetre.ShowDialog() != true)
        {
            return;
        }

        _pieceRecto = fenetre.RectoCapture;
        _pieceVerso = fenetre.VersoCapture;
        _pieceModifiee = true;
        MettreAJourApercuPiece();

        TextePiece.Text =
            "Pièce filmée. En enregistrant, elle sera marquée comme vérifiée par vous.";
    }

    private void RetirerPiece_Click(object sender, RoutedEventArgs e)
    {
        _pieceRecto = null;
        _pieceVerso = null;
        _pieceModifiee = true;
        MettreAJourApercuPiece();

        TextePiece.Text = "Pièce retirée. Le numéro peut être saisi manuellement.";
    }

    // Clic sur l'aperçu du recto : on l'ouvre en grand avec le zoom.
    private void OuvrirRecto_Click(object sender, MouseButtonEventArgs e)
    {
        if (ImageRecto.Source is ImageSource image)
        {
            new FenetreVisionneusePiece(image, "Recto") { Owner = this }.ShowDialog();
        }
    }

    // Clic sur l'aperçu du verso : même chose.
    private void OuvrirVerso_Click(object sender, MouseButtonEventArgs e)
    {
        if (ImageVerso.Source is ImageSource image)
        {
            new FenetreVisionneusePiece(image, "Verso") { Owner = this }.ShowDialog();
        }
    }

    private void MettreAJourApercu()
    {
        var prenom = ChampPrenom.Text.Trim();
        var nom = ChampNom.Text.Trim();

        AvatarApercu.Photo = OutilsPhoto.VersImage(_photo);
        AvatarApercu.Initiales =
            (prenom.Length > 0 ? prenom[..1] : "") +
            (nom.Length > 0 ? nom[..1] : "");
    }

    private void ChoisirPhoto_Click(object sender, RoutedEventArgs e)
    {
        var photo = OutilsPhoto.ChoisirPhoto(this);

        if (photo is null)
        {
            return;
        }

        _photo = photo;
        _photoModifiee = true;
        MettreAJourApercu();
    }

    private void RetirerPhoto_Click(object sender, RoutedEventArgs e)
    {
        _photo = null;
        _photoModifiee = true;
        MettreAJourApercu();
    }

    private async void Enregistrer_Click(object sender, RoutedEventArgs e)
    {
        TexteErreur.Text = "";
        BoutonEnregistrer.IsEnabled = false;

        try
        {
            if (_client is null)
            {
                ClientEnregistre = await _service.AjouterAsync(
                    ChampNom.Text,
                    ChampPrenom.Text,
                    ChampTelephone.Text,
                    ChampEmail.Text,
                    ChampAdresse.Text,
                    ChampPiece.Text,
                    _photo);
            }
            else
            {
                ClientEnregistre = _client;

                await _service.ModifierAsync(
                    _client.Id,
                    ChampNom.Text,
                    ChampPrenom.Text,
                    ChampTelephone.Text,
                    ChampEmail.Text,
                    ChampAdresse.Text,
                    ChampPiece.Text);

                if (_photoModifiee)
                {
                    await _service.EnregistrerPhotoAsync(_client.Id, _photo);
                }
            }

            var id = ClientEnregistre!.Id;

            if (_pieceModifiee)
            {
                await _service.EnregistrerPieceAsync(id, _pieceRecto, _pieceVerso);
            }

            Enregistre = true;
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
