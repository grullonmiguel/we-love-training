using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Animation;

namespace WeLoveTraining.Controls
{
    /// <summary>
    /// Shows its content at full height when <see cref="IsExpanded"/>, or clipped to <see cref="CollapsedHeight"/> when not, and slides
    /// between the two (its real height is animated, so what sits below moves with it). With CollapsedHeight 0 it also fades and is
    /// collapsed when closed, so hidden fields leave the tab order: the Scenarios search box. With a CollapsedHeight above 0 it shows
    /// the first row only: the worksheet chips.
    /// </summary>
    public sealed class RevealPanel : ContentControl
    {
        private static readonly Duration SlideDuration = new(TimeSpan.FromMilliseconds(200));

        public static readonly DependencyProperty IsExpandedProperty = DependencyProperty.Register(
            nameof(IsExpanded), typeof(bool), typeof(RevealPanel),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, (d, _) => ((RevealPanel)d).Slide()));

        public static readonly DependencyProperty CollapsedHeightProperty = DependencyProperty.Register(
            nameof(CollapsedHeight), typeof(double), typeof(RevealPanel), new PropertyMetadata(0.0, (d, _) => ((RevealPanel)d).Snap()));

        public bool IsExpanded
        {
            get => (bool)GetValue(IsExpandedProperty);
            set => SetValue(IsExpandedProperty, value);
        }

        /// <summary>Height shown while not expanded; 0 hides the content.</summary>
        public double CollapsedHeight
        {
            get => (double)GetValue(CollapsedHeightProperty);
            set => SetValue(CollapsedHeightProperty, value);
        }

        public RevealPanel()
        {
            ClipToBounds = true;
            Focusable = false;
            Loaded += (_, _) => Snap();
        }

        /// <summary>The resting state, without animation (first show, or CollapsedHeight changed).</summary>
        private void Snap()
        {
            BeginAnimation(HeightProperty, null);
            BeginAnimation(OpacityProperty, null);
            Height = IsExpanded ? double.NaN : CollapsedHeight;
            bool hidden = !IsExpanded && CollapsedHeight <= 0;
            Opacity = hidden ? 0 : 1;
            Visibility = hidden ? Visibility.Collapsed : Visibility.Visible;
        }

        private void Slide()
        {
            if (!IsLoaded)
            {
                Snap();
                return;
            }

            bool fades = CollapsedHeight <= 0;
            double from = Visibility == Visibility.Visible ? ActualHeight : 0;
            Visibility = Visibility.Visible;

            // The content's own height: measure it unconstrained at the current width.
            double to = CollapsedHeight;
            if (IsExpanded)
            {
                BeginAnimation(HeightProperty, null);
                Height = double.NaN;
                Measure(new Size(ActualWidth > 0 ? ActualWidth : double.PositiveInfinity, double.PositiveInfinity));
                to = DesiredSize.Height;
            }

            var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
            var height = new DoubleAnimation(from, to, SlideDuration) { EasingFunction = ease, FillBehavior = FillBehavior.Stop };
            bool expanding = IsExpanded;
            height.Completed += (_, _) =>
            {
                if (IsExpanded == expanding)
                {
                    Snap(); // auto height when open (content can grow), fixed when closed
                }
            };
            Height = to;
            BeginAnimation(HeightProperty, height);

            if (fades)
            {
                BeginAnimation(OpacityProperty, new DoubleAnimation(expanding ? 1 : 0, SlideDuration) { EasingFunction = ease });
            }
        }
    }
}
