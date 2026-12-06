using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace NetworkToolbox.Views;

/// <summary>Turns a resource key string (e.g. "IconSearch") into the resource.</summary>
public sealed class ResourceKeyConverter : IValueConverter
{
    public object? Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is string key ? Application.Current.TryFindResource(key) : null;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
