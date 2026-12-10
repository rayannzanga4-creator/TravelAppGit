using System.IO;
using System.Windows;
using System.Windows.Media.Imaging;
using Dessin = System.Drawing;
using DessinImage = System.Drawing.Image;

namespace TravelApp.App.Services;

// Aide pour choisir une photo et la réduire avant de l'enregistrer en base.
public static class OutilsPhoto
{
    // Ouvre le sélecteur de fichiers et renvoie la photo réduite,
    // ou null si l'utilisateur annule.
    public static byte[]? ChoisirPhoto(Window proprietaire)
    {
        var dialogue = new Microsoft.Win32.OpenFileDialog
        {
            Title = "Choisir une photo",
            Filter = "Images|*.jpg;*.jpeg;*.png;*.bmp",
        };

        if (dialogue.ShowDialog(proprietaire) != true)
        {
            return null;
        }

        return Redimensionner(File.ReadAllBytes(dialogue.FileName));
    }

    // Réduit l'image à 256 pixels maximum et la convertit en JPEG.
    // Une petite photo évite d'alourdir la base de données.
    public static byte[] Redimensionner(byte[] source)
    {
        using var fluxEntree = new MemoryStream(source);
        using var image = DessinImage.FromStream(fluxEntree);

        const int tailleMax = 256;
        var ratio = Math.Min(
            (double)tailleMax / image.Width,
            (double)tailleMax / image.Height);

        var largeur = Math.Max(1, (int)(image.Width * ratio));
        var hauteur = Math.Max(1, (int)(image.Height * ratio));

        using var miniature = new Dessin.Bitmap(largeur, hauteur);
        using (var dessin = Dessin.Graphics.FromImage(miniature))
        {
            dessin.InterpolationMode =
                System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
            dessin.DrawImage(image, 0, 0, largeur, hauteur);
        }

        using var fluxSortie = new MemoryStream();
        miniature.Save(fluxSortie, Dessin.Imaging.ImageFormat.Jpeg);
        return fluxSortie.ToArray();
    }

    // Transforme les octets de la base en image affichable par WPF.
    public static BitmapImage? VersImage(byte[]? donnees)
    {
        if (donnees is null || donnees.Length == 0)
        {
            return null;
        }

        using var flux = new MemoryStream(donnees);
        var image = new BitmapImage();
        image.BeginInit();
        image.CacheOption = BitmapCacheOption.OnLoad;
        image.StreamSource = flux;
        image.EndInit();
        image.Freeze();
        return image;
    }
}
