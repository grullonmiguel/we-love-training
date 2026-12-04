using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace WeLoveTraining.Converters
{
    /// <summary>Visible when the string is null or empty, Collapsed otherwise. Drives a placeholder/hint.</summary>
    public sealed class StringIsEmptyToVisibilityConverter : IValueConverter
    {
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
            string.IsNullOrEmpty(value as string) ? Visibility.Visible : Visibility.Collapsed;

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
            throw new NotSupportedException();
    }
}
