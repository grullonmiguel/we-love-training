using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using WeLoveTraining.Models;

namespace WeLoveTraining.Converters
{
    /// <summary>
    /// <see cref="EventLogLevel"/> to the text brush of an event log line. The colors are the fixed tokens in Styles/Tokens/Brushes.xaml,
    /// looked up by key, so this class holds no hex values.
    /// </summary>
    public sealed class EventLogLevelToBrushConverter : IValueConverter
    {
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            string key = value switch
            {
                EventLogLevel.Command => "SuccessBrush",
                EventLogLevel.Success => "LogSuccessBrush",
                EventLogLevel.Warning => "LogWarningBrush",
                EventLogLevel.Error => "ErrorBrush",
                _ => "AppSubtleForegroundBrush",
            };

            return Application.Current.TryFindResource(key) as Brush ?? Brushes.Gray;
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
            throw new NotSupportedException();
    }
}