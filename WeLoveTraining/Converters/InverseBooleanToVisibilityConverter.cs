using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace WeLoveTraining.Converters
{
    /// <summary>Visible when false, Collapsed when true &#8212; the opposite of <see cref="BooleanToVisibilityConverter"/>.</summary>
    public sealed class InverseBooleanToVisibilityConverter : IValueConverter
    {
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
            value is true ? Visibility.Collapsed : Visibility.Visible;

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
            throw new NotSupportedException();
    }
}
