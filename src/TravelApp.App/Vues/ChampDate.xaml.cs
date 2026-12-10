using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace TravelApp.App.Vues;

// Un champ de date sombre avec son propre mini-calendrier.
// On l'a fait nous-mêmes pour garder le même style visuel que l'application.
public partial class ChampDate : UserControl
{
    private static readonly CultureInfo Francais = CultureInfo.GetCultureInfo("fr-FR");

    // Le mois affiché dans le calendrier (le 1er jour de ce mois).
    private DateTime _moisAffiche = new(DateTime.Today.Year, DateTime.Today.Month, 1);

    // La date choisie (null = aucune date). Même nom que le DatePicker de Windows
    // pour que le code existant continue de fonctionner.
    public static readonly DependencyProperty SelectedDateProperty =
        DependencyProperty.Register(
            nameof(SelectedDate),
            typeof(DateTime?),
            typeof(ChampDate),
            new PropertyMetadata(null, OnDateChanged));

    public DateTime? SelectedDate
    {
        get => (DateTime?)GetValue(SelectedDateProperty);
        set => SetValue(SelectedDateProperty, value);
    }

    public ChampDate()
    {
        InitializeComponent();

        // Noms des jours : lundi -> dimanche (le calendrier français commence le lundi).
        var jours = new[]
        {
            DayOfWeek.Monday,
            DayOfWeek.Tuesday,
            DayOfWeek.Wednesday,
            DayOfWeek.Thursday,
            DayOfWeek.Friday,
            DayOfWeek.Saturday,
            DayOfWeek.Sunday,
        };

        foreach (var jour in jours)
        {
            LigneJours.Children.Add(new TextBlock
            {
                Text = Francais.DateTimeFormat.AbbreviatedDayNames[(int)jour],
                HorizontalAlignment = HorizontalAlignment.Center,
                FontSize = 11,
                Foreground = (Brush)FindResource("TexteSecondaire"),
            });
        }

        ActualiserTexte();
        ActualiserGrille();
    }

    private static void OnDateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var champ = (ChampDate)d;
        champ.ActualiserTexte();
        champ.ActualiserGrille();
    }

    // Affiche la date choisie dans le champ (ex. "07/12/2026").
    private void ActualiserTexte()
    {
        TexteDate.Text = SelectedDate is null
            ? ""
            : SelectedDate.Value.ToString("dd/MM/yyyy", Francais);
    }

    private void Ouvrir_Click(object sender, RoutedEventArgs e)
    {
        // On ouvre le calendrier sur le mois de la date choisie.
        if (SelectedDate is not null)
        {
            _moisAffiche = new DateTime(SelectedDate.Value.Year, SelectedDate.Value.Month, 1);
        }

        ActualiserGrille();
        Calendrier.IsOpen = true;
    }

    private void MoisPrecedent_Click(object sender, RoutedEventArgs e)
    {
        _moisAffiche = _moisAffiche.AddMonths(-1);
        ActualiserGrille();
    }

    private void MoisSuivant_Click(object sender, RoutedEventArgs e)
    {
        _moisAffiche = _moisAffiche.AddMonths(1);
        ActualiserGrille();
    }

    // Remplit le titre (mois + année) et la grille des jours.
    private void ActualiserGrille()
    {
        TexteMois.Text = _moisAffiche.ToString("MMMM yyyy", Francais);

        GrilleJours.Children.Clear();

        // Décalage de la 1re case : lundi = 0 ... dimanche = 6.
        var decalage = ((int)_moisAffiche.DayOfWeek + 6) % 7;

        // On affiche toujours 42 cases (6 semaines x 7 jours).
        for (var i = 0; i < 42; i++)
        {
            var date = _moisAffiche.AddDays(i - decalage);

            var bouton = new Button
            {
                Content = date.Day.ToString(Francais),
                Tag = date,
                Style = (Style)FindResource("BoutonJour"),
            };

            // Les jours des mois voisins sont plus discrets.
            if (date.Month != _moisAffiche.Month)
            {
                bouton.Foreground = new SolidColorBrush(Color.FromRgb(0x4A, 0x58, 0x66));
            }

            // Le jour choisi est en cyan.
            if (SelectedDate is not null && date.Date == SelectedDate.Value.Date)
            {
                bouton.Background = (Brush)FindResource("Cyan");
                bouton.Foreground = new SolidColorBrush(Color.FromRgb(0x0B, 0x0F, 0x14));
                bouton.FontWeight = FontWeights.Bold;
            }

            bouton.Click += Jour_Click;
            GrilleJours.Children.Add(bouton);
        }
    }

    private void Jour_Click(object sender, RoutedEventArgs e)
    {
        var bouton = (Button)sender;
        SelectedDate = (DateTime)bouton.Tag;
        Calendrier.IsOpen = false;
    }
}
