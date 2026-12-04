using System.Globalization;
using System.Windows.Data;

namespace WeLoveTraining.Converters
{
    /// <summary>Flips a bool. Used to enable a control only while a related flag is false.</summary>
    public sealed class InverseBooleanConverter : IValueConverter
    {
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
            !(value is true);

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
            !(value is true);
    }
}
