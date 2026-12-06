using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Shapes;

namespace NetworkToolbox.Views;

/// <summary>A 24×24 stroke icon scaled to Width×Height. Colour = inherited TextElement.Foreground.</summary>
public sealed class Icon : Viewbox
{
    public static readonly DependencyProperty DataProperty = DependencyProperty.Register(
        nameof(Data), typeof(Geometry), typeof(Icon), new PropertyMetadata(null, OnDataChanged));

    private readonly Path _path = new() { Width = 24, Height = 24, StrokeThickness = 2 };

    public Icon()
    {
        Width = 16;
        Height = 16;
        Child = _path;
        _path.SetBinding(Shape.StrokeProperty, new Binding
        {
            Path = new PropertyPath(TextElement.ForegroundProperty),
            RelativeSource = RelativeSource.Self,
        });
    }

    public Geometry? Data
    {
        get => (Geometry?)GetValue(DataProperty);
        set => SetValue(DataProperty, value);
    }

    private static void OnDataChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((Icon)d)._path.Data = (Geometry?)e.NewValue;
}
