using System.Windows;

namespace TravelApp.App.Services;

// Permet d'afficher un texte d'aide dans un champ vide (placeholder) :
// <TextBox services:ChampIndication.Indication="Ex. Bus, Minibus" />
public static class ChampIndication
{
    public static readonly DependencyProperty IndicationProperty =
        DependencyProperty.RegisterAttached(
            "Indication",
            typeof(string),
            typeof(ChampIndication),
            new PropertyMetadata(""));

    public static string GetIndication(DependencyObject element)
    {
        return (string)element.GetValue(IndicationProperty);
    }

    public static void SetIndication(DependencyObject element, string valeur)
    {
        element.SetValue(IndicationProperty, valeur);
    }
}
