using System.Windows;
using System.Windows.Controls;

namespace WeLoveTraining.Controls
{
    /// <summary>
    /// A white section card with a title on the left and a small chevron button at the top right that collapses the card
    /// to just its title row, and expands it again. The look is in Styles/Controls/Cards.xaml (same flat card as
    /// <c>ContentCardStyle</c>).
    /// <code>
    /// &lt;controls:SectionCard Header="Session &amp;amp; Enrollment"&gt; ...content... &lt;/controls:SectionCard&gt;
    /// </code>
    /// <see cref="IsExpanded"/> is two-way, so it can be bound if the state ever needs to be remembered or driven from a view-model.
    /// </summary>
    public class SectionCard : HeaderedContentControl
    {
        public static readonly DependencyProperty IsExpandedProperty = DependencyProperty.Register(
            nameof(IsExpanded), typeof(bool), typeof(SectionCard),
            new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

        /// <summary>True: the content is shown. False: only the title row is. Default true.</summary>
        public bool IsExpanded
        {
            get => (bool)GetValue(IsExpandedProperty);
            set => SetValue(IsExpandedProperty, value);
        }
    }
}