using System.Windows;
using System.Windows.Controls;
using NetworkToolbox.Core.Models;

namespace NetworkToolbox.Views;

/// <summary>Coloured status strip under the page header. Colours per <see cref="BannerKind"/> live in Styles.xaml.</summary>
public sealed class StatusBanner : ContentControl
{
    public static readonly DependencyProperty KindProperty = DependencyProperty.Register(
        nameof(Kind), typeof(BannerKind), typeof(StatusBanner), new PropertyMetadata(BannerKind.Idle));

    public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(
        nameof(Title), typeof(string), typeof(StatusBanner), new PropertyMetadata(""));

    public BannerKind Kind
    {
        get => (BannerKind)GetValue(KindProperty);
        set => SetValue(KindProperty, value);
    }

    public string Title
    {
        get => (string)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }
}
