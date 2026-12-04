using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace WeLoveTraining.Converters
{
    /// <summary>Collapsed when the value is null or an empty/whitespace string; Visible otherwise.</summary>
    public sealed class NullToCollapsedConverter : IValueConverter
    {
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
            value is null || (value is string s && string.IsNullOrWhiteSpace(s))
                ? Visibility.Collapsed
                : Visibility.Visible;

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
            throw new NotSupportedException();
    }
}
