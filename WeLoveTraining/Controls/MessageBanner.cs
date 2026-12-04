using System.Windows;
using System.Windows.Controls;
using WeLoveTraining.Models;

namespace WeLoveTraining.Controls
{
    /// <summary>
    /// An inline message with the colors and icon of its <see cref="Severity"/> (success, warning or error): a tinted
    /// background, an outline and an icon in the status color, then an optional bold title, the message, and an optional
    /// action (for example a "Retry" button) on the right. Look and template: Styles/Controls/Banners.xaml.
    /// <code>
    /// &lt;controls:MessageBanner Severity="{Binding StatusSeverity}" Title="{Binding StatusTitle}" Message="{Binding StatusMessage}"
    ///                         Visibility="{Binding StatusMessage, Converter={StaticResource NullToCollapsedConverter}}" /&gt;
    /// </code>
    /// The control does not hide itself: bind Visibility as above when there may be nothing to show.
    /// The status colors are fixed tokens (SuccessBrush, WarningBrush, ErrorBrush), so they do not change with the primary color.
    /// </summary>
    public class MessageBanner : Control
    {
        public static readonly DependencyProperty SeverityProperty = DependencyProperty.Register(
            nameof(Severity), typeof(MessageSeverity), typeof(MessageBanner), new PropertyMetadata(MessageSeverity.Warning));

        public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(
            nameof(Title), typeof(string), typeof(MessageBanner), new PropertyMetadata(null));

        public static readonly DependencyProperty MessageProperty = DependencyProperty.Register(
            nameof(Message), typeof(string), typeof(MessageBanner), new PropertyMetadata(null));

        public static readonly DependencyProperty ActionContentProperty = DependencyProperty.Register(
            nameof(ActionContent), typeof(object), typeof(MessageBanner), new PropertyMetadata(null));

        /// <summary>Success (green), Warning (amber) or Error (red). Default Warning.</summary>
        public MessageSeverity Severity
        {
            get => (MessageSeverity)GetValue(SeverityProperty);
            set => SetValue(SeverityProperty, value);
        }

        /// <summary>Optional bold first line. Hidden when empty.</summary>
        public string? Title
        {
            get => (string?)GetValue(TitleProperty);
            set => SetValue(TitleProperty, value);
        }

        /// <summary>The message text. Wraps.</summary>
        public string? Message
        {
            get => (string?)GetValue(MessageProperty);
            set => SetValue(MessageProperty, value);
        }

        /// <summary>Optional content on the right, usually a text button. Hidden when null.</summary>
        public object? ActionContent
        {
            get => GetValue(ActionContentProperty);
            set => SetValue(ActionContentProperty, value);
        }
    }
}
