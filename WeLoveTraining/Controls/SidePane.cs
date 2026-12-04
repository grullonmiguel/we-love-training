using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media.Animation;

namespace WeLoveTraining.Controls
{
    /// <summary>
    /// A pane that sits at the left of a page and pushes the content next to it aside (it takes layout space, unlike
    /// <see cref="FlyoutPanel"/>, which floats over the page). Like the chat list in Microsoft Teams:
    /// <list type="bullet">
    /// <item><see cref="IsOpen"/>: whether the pane is there at all. Turning it on slides it out from the left edge.</item>
    /// <item><see cref="IsExpanded"/>: full width (<see cref="ExpandedWidth"/>), or a narrow rail
    /// (<see cref="CollapsedWidth"/>) holding only a button that brings it back.</item>
    /// </list>
    /// Both are two-way, so bind them to a <see cref="ViewModels.Controls.FlyoutViewModel"/> (or any bool).
    /// <para>
    /// Resizing never follows the mouse. The handle on the right edge only decides the state: drag it left (about 30 px)
    /// and the pane animates to the rail, drag it right and it animates back to full width, and a plain click toggles.
    /// The rail's own button also expands it. Look and template: Styles/Controls/Panes.xaml.
    /// </para>
    /// <para>
    /// Placement: in a Grid column with Width="Auto", and the content that should be pushed in the next column.
    /// While collapsing, the content keeps its full width and is clipped, so it does not reflow during the animation.
    /// </para>
    /// </summary>
    [TemplatePart(Name = PartRoot, Type = typeof(FrameworkElement))]
    [TemplatePart(Name = PartBody, Type = typeof(FrameworkElement))]
    [TemplatePart(Name = PartRail, Type = typeof(FrameworkElement))]
    [TemplatePart(Name = PartExpandButton, Type = typeof(ButtonBase))]
    [TemplatePart(Name = PartResizeHandle, Type = typeof(Thumb))]
    public class SidePane : ContentControl
    {
        private const string PartRoot = "PART_Root";
        private const string PartBody = "PART_Body";
        private const string PartRail = "PART_Rail";
        private const string PartExpandButton = "PART_ExpandButton";
        private const string PartResizeHandle = "PART_ResizeHandle";

        /// <summary>How far the handle must be dragged before the pane changes state.</summary>
        private const double DragThreshold = 30;

        /// <summary>A press-and-release that moved less than this counts as a click.</summary>
        private const double ClickTolerance = 3;

        public static readonly DependencyProperty IsOpenProperty = DependencyProperty.Register(
            nameof(IsOpen), typeof(bool), typeof(SidePane),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                (d, _) => ((SidePane)d).Apply(animate: true)));

        public static readonly DependencyProperty IsExpandedProperty = DependencyProperty.Register(
            nameof(IsExpanded), typeof(bool), typeof(SidePane),
            new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                (d, _) => ((SidePane)d).Apply(animate: true)));

        public static readonly DependencyProperty ExpandedWidthProperty = DependencyProperty.Register(
            nameof(ExpandedWidth), typeof(double), typeof(SidePane),
            new PropertyMetadata(320d, (d, _) => ((SidePane)d).Apply(animate: false)));

        public static readonly DependencyProperty CollapsedWidthProperty = DependencyProperty.Register(
            nameof(CollapsedWidth), typeof(double), typeof(SidePane),
            new PropertyMetadata(48d, (d, _) => ((SidePane)d).Apply(animate: false)));

        private FrameworkElement? _root;
        private FrameworkElement? _body;
        private FrameworkElement? _rail;
        private ButtonBase? _expandButton;
        private Thumb? _handle;

        private int _version;
        private double _dragTotal;
        private bool _dragHandled;

        public SidePane()
        {
            Loaded += (_, _) => Apply(animate: false);
        }

        /// <summary>True: the pane is shown (full width or as a rail). False: gone. Two-way.</summary>
        public bool IsOpen
        {
            get => (bool)GetValue(IsOpenProperty);
            set => SetValue(IsOpenProperty, value);
        }

        /// <summary>True: full width. False: the narrow rail. Two-way.</summary>
        public bool IsExpanded
        {
            get => (bool)GetValue(IsExpandedProperty);
            set => SetValue(IsExpandedProperty, value);
        }

        /// <summary>Width when expanded. Default 320.</summary>
        public double ExpandedWidth
        {
            get => (double)GetValue(ExpandedWidthProperty);
            set => SetValue(ExpandedWidthProperty, value);
        }

        /// <summary>Width of the rail when collapsed. Default 48.</summary>
        public double CollapsedWidth
        {
            get => (double)GetValue(CollapsedWidthProperty);
            set => SetValue(CollapsedWidthProperty, value);
        }

        public override void OnApplyTemplate()
        {
            if (_expandButton is not null)
            {
                _expandButton.Click -= OnExpandClick;
            }

            if (_handle is not null)
            {
                _handle.DragStarted -= OnDragStarted;
                _handle.DragDelta -= OnDragDelta;
                _handle.DragCompleted -= OnDragCompleted;
            }

            base.OnApplyTemplate();

            _root = GetTemplateChild(PartRoot) as FrameworkElement;
            _body = GetTemplateChild(PartBody) as FrameworkElement;
            _rail = GetTemplateChild(PartRail) as FrameworkElement;
            _expandButton = GetTemplateChild(PartExpandButton) as ButtonBase;
            _handle = GetTemplateChild(PartResizeHandle) as Thumb;

            if (_expandButton is not null)
            {
                _expandButton.Click += OnExpandClick;
            }

            if (_handle is not null)
            {
                _handle.DragStarted += OnDragStarted;
                _handle.DragDelta += OnDragDelta;
                _handle.DragCompleted += OnDragCompleted;
            }

            Apply(animate: false);
        }

        private void OnExpandClick(object sender, RoutedEventArgs e) => IsExpanded = true;

        private void OnDragStarted(object sender, DragStartedEventArgs e)
        {
            _dragTotal = 0;
            _dragHandled = false;
        }

        private void OnDragDelta(object sender, DragDeltaEventArgs e)
        {
            _dragTotal += e.HorizontalChange;

            // One decision per drag. The pane then animates by itself, so later movement is ignored.
            if (_dragHandled)
            {
                return;
            }

            if (_dragTotal <= -DragThreshold && IsExpanded)
            {
                _dragHandled = true;
                IsExpanded = false;
            }
            else if (_dragTotal >= DragThreshold && !IsExpanded)
            {
                _dragHandled = true;
                IsExpanded = true;
            }
        }

        private void OnDragCompleted(object sender, DragCompletedEventArgs e)
        {
            if (!_dragHandled && Math.Abs(_dragTotal) < ClickTolerance)
            {
                IsExpanded = !IsExpanded;
            }
        }

        private double TargetWidth => !IsOpen ? 0 : IsExpanded ? ExpandedWidth : CollapsedWidth;

        /// <summary>Moves the pane to the state IsOpen and IsExpanded describe, with or without animation.</summary>
        private void Apply(bool animate)
        {
            if (_root is null || _body is null || _rail is null)
            {
                return;
            }

            _version++;
            int version = _version;
            double target = TargetWidth;
            bool showBody = IsOpen && IsExpanded;
            bool showRail = IsOpen && !IsExpanded;

            // The body keeps its full width and the root clips it, so it never reflows while the width animates.
            _body.Width = ExpandedWidth;
            _rail.Width = CollapsedWidth;

            if (!animate || !IsLoaded)
            {
                _root.BeginAnimation(WidthProperty, null);
                _body.BeginAnimation(OpacityProperty, null);
                _root.Width = target;
                _root.Visibility = IsOpen ? Visibility.Visible : Visibility.Collapsed;
                _body.Opacity = showBody ? 1 : 0;
                _body.Visibility = showBody ? Visibility.Visible : Visibility.Hidden;
                _rail.Visibility = showRail ? Visibility.Visible : Visibility.Collapsed;
                return;
            }

            if (IsOpen)
            {
                _root.Visibility = Visibility.Visible;
            }

            // Content fades out as the pane narrows and in as it widens. The rail button appears once the pane has narrowed.
            if (showBody)
            {
                _rail.Visibility = Visibility.Collapsed;
                _body.Visibility = Visibility.Visible;
            }

            _body.BeginAnimation(OpacityProperty, new DoubleAnimation(showBody ? 1 : 0, AnimationDuration()));

            double from = _root.ActualWidth;
            var width = new DoubleAnimation(from, target, AnimationDuration()) { EasingFunction = AnimationEase() };
            width.Completed += (_, _) =>
            {
                if (version != _version)
                {
                    return; // A newer change took over.
                }

                _root.BeginAnimation(WidthProperty, null);
                _root.Width = target;
                _body.BeginAnimation(OpacityProperty, null);
                _body.Opacity = showBody ? 1 : 0;
                _body.Visibility = showBody ? Visibility.Visible : Visibility.Hidden;
                _rail.Visibility = showRail ? Visibility.Visible : Visibility.Collapsed;
                _root.Visibility = IsOpen ? Visibility.Visible : Visibility.Collapsed;
            };
            _root.BeginAnimation(WidthProperty, width);
        }

        private Duration AnimationDuration() =>
            TryFindResource("SidebarAnimationDuration") is Duration d ? d : new Duration(TimeSpan.FromMilliseconds(250));

        private IEasingFunction AnimationEase() =>
            TryFindResource("StandardEase") as IEasingFunction ?? new CubicEase { EasingMode = EasingMode.EaseOut };
    }
}
