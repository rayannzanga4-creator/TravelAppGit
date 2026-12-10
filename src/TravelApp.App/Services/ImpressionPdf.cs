using System.Diagnostics;
using System.IO;
using System.Windows;
using Microsoft.Web.WebView2.Wpf;

namespace TravelApp.App.Services;

// Transforme un document HTML en PDF, puis ouvre le PDF.
// On utilise le moteur WebView2 déjà présent dans l'application.
public static class ImpressionPdf
{
    public static async Task ImprimerAsync(string html, string nomFichier)
    {
        var dossier = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            "TravelAPP",
            "Documents");

        Directory.CreateDirectory(dossier);

        // On évite les caractères interdits dans les noms de fichiers.
        foreach (var interdit in Path.GetInvalidFileNameChars())
        {
            nomFichier = nomFichier.Replace(interdit, '-');
        }

        var cheminPdf = Path.Combine(dossier, nomFichier + ".pdf");

        var fenetre = new Window
        {
            Title = "Préparation du PDF…",
            Width = 760,
            Height = 560,
            WindowStartupLocation = WindowStartupLocation.CenterScreen,
            Background = System.Windows.Media.Brushes.White,
        };

        // On attache la fenêtre à la fenêtre principale pour qu'elle reste au-dessus.
        // On vérifie que ce n'est pas déjà elle-même : WPF refuse sinon.
        var principale = Application.Current.MainWindow;
        if (principale is not null && principale != fenetre)
        {
            fenetre.Owner = principale;
        }

        var navigateur = new WebView2
        {
            DefaultBackgroundColor = System.Drawing.Color.White,
        };

        fenetre.Content = navigateur;

        var pageChargee = new TaskCompletionSource<bool>();

        fenetre.Loaded += async (_, _) =>
        {
            try
            {
                await navigateur.EnsureCoreWebView2Async();
                navigateur.NavigationCompleted += (_, _) => pageChargee.TrySetResult(true);
                navigateur.NavigateToString(html);
            }
            catch (Exception ex)
            {
                pageChargee.TrySetException(ex);
            }
        };

        fenetre.Show();

        try
        {
            await pageChargee.Task;
            var reussi = await navigateur.CoreWebView2.PrintToPdfAsync(cheminPdf);

            if (!reussi)
            {
                throw new InvalidOperationException("La création du PDF a échoué.");
            }
        }
        finally
        {
            fenetre.Close();
        }

        Process.Start(new ProcessStartInfo(cheminPdf) { UseShellExecute = true });
    }
}
