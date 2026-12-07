using System.Windows;
using System.Windows.Controls;
using MaterialDesignThemes.Wpf;

namespace WeLoveTraining.Controls;

/// <summary>
/// A white card with an icon on a round tint, a title and a line of text, as on the About page. The look is in
/// Styles/Controls/Cards.xaml. Put several in a UniformGrid; each card's right margin is the gap between cards.
/// Optional content (a field, for example) goes under the text.
/// <code>
/// &lt;controls:FeatureCard Icon="Dumbbell" Title="Training" Text="Strength, volume and consistency." /&gt;
/// </code>
/// </summary>
public class FeatureCard : ContentControl
{
    public static readonly DependencyProperty IconProperty = DependencyProperty.Register(
        nameof(Icon), typeof(PackIconKind), typeof(FeatureCard), new PropertyMetadata(default(PackIconKind)));

    public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(
        nameof(Title), typeof(string), typeof(FeatureCard), new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty TextProperty = DependencyProperty.Register(
        nameof(Text), typeof(string), typeof(FeatureCard), new PropertyMetadata(string.Empty));

    /// <summary>Fades the theme color in from the left, as on the About page's hero card.</summary>
    public static readonly DependencyProperty TintedProperty = DependencyProperty.Register(
        nameof(Tinted), typeof(bool), typeof(FeatureCard), new PropertyMetadata(false));

    public bool Tinted
    {
        get => (bool)GetValue(TintedProperty);
        set => SetValue(TintedProperty, value);
    }

    public PackIconKind Icon
    {
        get => (PackIconKind)GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    public string Title
    {
        get => (string)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public string Text
    {
        get => (string)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }
}
