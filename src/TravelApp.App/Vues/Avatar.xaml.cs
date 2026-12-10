using System.Windows;
using System.Windows.Controls;

namespace TravelApp.App.Vues;

// Petit avatar rond : affiche la photo si elle existe,
// sinon les initiales de la personne.
public partial class Avatar : UserControl
{
    public static readonly DependencyProperty PhotoProperty =
        DependencyProperty.Register(
            nameof(Photo),
            typeof(System.Windows.Media.ImageSource),
            typeof(Avatar),
            new PropertyMetadata(null, OnPhotoChanged));

    public static readonly DependencyProperty InitialesProperty =
        DependencyProperty.Register(
            nameof(Initiales),
            typeof(string),
            typeof(Avatar),
            new PropertyMetadata("", OnInitialesChanged));

    public System.Windows.Media.ImageSource? Photo
    {
        get => (System.Windows.Media.ImageSource?)GetValue(PhotoProperty);
        set => SetValue(PhotoProperty, value);
    }

    public string Initiales
    {
        get => (string)GetValue(InitialesProperty);
        set => SetValue(InitialesProperty, value);
    }

    public Avatar()
    {
        InitializeComponent();
        SizeChanged += (_, _) =>
            TexteInitiales.FontSize = Math.Max(11, ActualHeight * 0.32);
    }

    private static void OnPhotoChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var avatar = (Avatar)d;
        avatar.PinceauPhoto.ImageSource = (System.Windows.Media.ImageSource?)e.NewValue;
        avatar.TexteInitiales.Visibility = e.NewValue is null
            ? Visibility.Visible
            : Visibility.Collapsed;
    }

    private static void OnInitialesChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((Avatar)d).TexteInitiales.Text = e.NewValue as string ?? "";
    }
}
