using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace WeLoveTraining.Controls
{
    /// <summary>The edge of its container a <see cref="FlyoutPanel"/> slides in from.</summary>
    public enum FlyoutSide
    {
        Left,
        Right,
    }

    /// <summary>
    /// A card that slides in from the left or right edge of its container, on top of the page.
    /// <list type="bullet">
    /// <item><see cref="IsOpen"/>: whether the flyout exists at all. The X button sets it to false.</item>
    /// <item><see cref="IsExpanded"/>: slid in, or minimized to the round chevron tab at the edge. The tab toggles it.</item>
    /// </list>
    /// Both are two-way, so bind them to a <see cref="ViewModels.Controls.FlyoutViewModel"/> (or any bool).
    /// <para>
    /// Size: it starts at <see cref="PreferredWidth"/> x <see cref="PreferredHeight"/> and shrinks when the container is
    /// smaller (for example when the window is resized), so it never runs past the edge. NaN height = full height.
    /// Infinity = fit the content (a toolbar: FlyoutBarStyle).
    /// </para>
    /// <para>
    /// Horizontal position: hugging its Side edge (the default), or HorizontalAlignment="Center" for a bar that sits in the
    /// middle and minimizes to the Side edge (FlyoutBarStyle, a floating toolbar).
    /// </para>
    /// <para>
    /// Vertical position: VerticalAlignment (Top by default, or Center / Bottom) plus Margin, e.g. Margin="8,120,8,8"
    /// to start lower. Background: only the primary color; content brings its own background if it needs one.
    /// </para>
    /// <para>
    /// Placement: put it in a Grid that covers the page, after the page content, with no padding between it and the page
    /// edge. The container must clip (PageHost does), so the slid-out card is hidden. Look and template: Styles/Controls/Cards.xaml.
    /// </para>
    /// </summary>
    [TemplatePart(Name = PartRoot, Type = typeof(FrameworkElement))]
    [TemplatePart(Name = PartToggleButton, Type = typeof(ButtonBase))]
    [TemplatePart(Name = PartCloseButton, Type = typeof(ButtonBase))]
    [TemplatePart(Name = PartCard, Type = typeof(FrameworkElement))]
    public class FlyoutPanel : ContentControl
    {
        private const string PartRoot = "PART_Root";
        private const string PartCard = "PART_Card";
        private const string PartToggleButton = "PART_ToggleButton";
        private const string PartCloseButton = "PART_CloseButton";

        /// <summary>Extra distance when fully closed so the tab and the shadow leave the screen too.</summary>
        private const double ClosedExtraOffset = 72;

        public static readonly DependencyProperty SideProperty = DependencyProperty.Register(
            nameof(Side), typeof(FlyoutSide), typeof(FlyoutPanel),
            new FrameworkPropertyMetadata(FlyoutSide.Right, (d, _) => ((FlyoutPanel)d).Snap()));

        public static readonly DependencyProperty IsOpenProperty = DependencyProperty.Register(
            nameof(IsOpen), typeof(bool), typeof(FlyoutPanel),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                (d, _) => ((FlyoutPanel)d).OnIsOpenChanged()));

        public static readonly DependencyProperty IsExpandedProperty = DependencyProperty.Register(
            nameof(IsExpanded), typeof(bool), typeof(FlyoutPanel),
            new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                (d, _) => ((FlyoutPanel)d).OnIsExpandedChanged()));

        public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(
            nameof(Title), typeof(string), typeof(FlyoutPanel), new PropertyMetadata(string.Empty));

        public static readonly DependencyProperty SubtitleProperty = DependencyProperty.Register(
            nameof(Subtitle), typeof(string), typeof(FlyoutPanel), new PropertyMetadata(null));

        public static readonly DependencyProperty HeaderContentProperty = DependencyProperty.Register(
            nameof(HeaderContent), typeof(object), typeof(FlyoutPanel), new PropertyMetadata(null));

        public static readonly DependencyProperty PreferredWidthProperty = DependencyProperty.Register(
            nameof(PreferredWidth), typeof(double), typeof(FlyoutPanel),
            new FrameworkPropertyMetadata(400d, FrameworkPropertyMetadataOptions.AffectsMeasure));

        public static readonly DependencyProperty PreferredHeightProperty = DependencyProperty.Register(
            nameof(PreferredHeight), typeof(double), typeof(FlyoutPanel),
            new FrameworkPropertyMetadata(double.NaN, FrameworkPropertyMetadataOptions.AffectsMeasure));

        private readonly TranslateTransform _slide = new();
        private FrameworkElement? _root;
        private FrameworkElement? _card;
        private FrameworkElement? _container;
        private ButtonBase? _toggleButton;
        private ButtonBase? _closeButton;

        public FlyoutPanel()
        {
            Loaded += (_, _) =>
            {
                // A centered flyout moves when its container resizes, so its slide distance changes with it.
                if (_container is not null)
                {
                    _container.SizeChanged -= OnContainerSizeChanged;
                }

                _container = VisualParent as FrameworkElement;
                if (_container is not null)
                {
                    _container.SizeChanged += OnContainerSizeChanged;
                }

                Snap();
            };
            Unloaded += (_, _) =>
            {
                if (_container is not null)
                {
                    _container.SizeChanged -= OnContainerSizeChanged;
                    _container = null;
                }
            };
            SizeChanged += (_, e) =>
            {
                // The slide distance depends on the width only. A vertical resize just changes the height.
                if (e.WidthChanged)
                {
                    Snap();
                }
            };
        }

        /// <summary>Edge it slides in from. Default Right.</summary>
        public FlyoutSide Side
        {
            get => (FlyoutSide)GetValue(SideProperty);
            set => SetValue(SideProperty, value);
        }

        /// <summary>True: shown (expanded or minimized). False: fully closed. Two-way.</summary>
        public bool IsOpen
        {
            get => (bool)GetValue(IsOpenProperty);
            set => SetValue(IsOpenProperty, value);
        }

        /// <summary>True: slid in. False: minimized to the tab at the edge. Two-way.</summary>
        public bool IsExpanded
        {
            get => (bool)GetValue(IsExpandedProperty);
            set => SetValue(IsExpandedProperty, value);
        }

        public string Title
        {
            get => (string)GetValue(TitleProperty);
            set => SetValue(TitleProperty, value);
        }

        /// <summary>Optional second line under the title. Hidden when empty.</summary>
        public string? Subtitle
        {
            get => (string?)GetValue(SubtitleProperty);
            set => SetValue(SubtitleProperty, value);
        }

        /// <summary>Optional extra header items (for example icon buttons), shown left of the X button.</summary>
        public object? HeaderContent
        {
            get => GetValue(HeaderContentProperty);
            set => SetValue(HeaderContentProperty, value);
        }

        /// <summary>Starting width. Shrinks if the container is narrower. NaN = full width, Infinity = fit the content.</summary>
        public double PreferredWidth
        {
            get => (double)GetValue(PreferredWidthProperty);
            set => SetValue(PreferredWidthProperty, value);
        }

        /// <summary>Starting height. Shrinks if the container is shorter. NaN (default) = full height, Infinity = fit the content.</summary>
        public double PreferredHeight
        {
            get => (double)GetValue(PreferredHeightProperty);
            set => SetValue(PreferredHeightProperty, value);
        }

        public override void OnApplyTemplate()
        {
            if (_toggleButton is not null)
            {
                _toggleButton.Click -= OnToggleClick;
            }

            if (_closeButton is not null)
            {
                _closeButton.Click -= OnCloseClick;
            }

            base.OnApplyTemplate();

            _root = GetTemplateChild(PartRoot) as FrameworkElement;
            _card = GetTemplateChild(PartCard) as FrameworkElement;
            _toggleButton = GetTemplateChild(PartToggleButton) as ButtonBase;
            _closeButton = GetTemplateChild(PartCloseButton) as ButtonBase;

            if (_root is not null)
            {
                _root.RenderTransform = _slide;
            }

            if (_toggleButton is not null)
            {
                _toggleButton.Click += OnToggleClick;
            }

            if (_closeButton is not null)
            {
                _closeButton.Click += OnCloseClick;
            }

            Snap();
        }

        /// <summary>
        /// Takes the preferred size, or all the room there is when the container is smaller. With VerticalAlignment=Top
        /// (the default style) this is what makes the card shrink as soon as the window edge reaches it.
        /// </summary>
        protected override Size MeasureOverride(Size constraint)
        {
            var target = new Size(Fit(PreferredWidth, constraint.Width), Fit(PreferredHeight, constraint.Height));
            var content = base.MeasureOverride(target);
            return new Size(Pick(PreferredWidth, target.Width, content.Width), Pick(PreferredHeight, target.Height, content.Height));
        }

        private static double Pick(double preferred, double target, double content) =>
            double.IsInfinity(target) || double.IsPositiveInfinity(preferred) ? content : target;

        private void OnContainerSizeChanged(object sender, SizeChangedEventArgs e)
        {
            if (e.WidthChanged)
            {
                Snap();
            }
        }

        private static double Fit(double preferred, double available) =>
            double.IsNaN(preferred) ? available : Math.Min(preferred, available);

        private void OnToggleClick(object sender, RoutedEventArgs e) => IsExpanded = !IsExpanded;

        private void OnCloseClick(object sender, RoutedEventArgs e) => IsOpen = false;

        private void OnIsOpenChanged()
        {
            if (_root is null || !IsLoaded)
            {
                Snap();
                return;
            }

            if (IsOpen)
            {
                if (_root.Visibility != Visibility.Visible)
                {
                    // Start fully off screen, then slide in.
                    SetOffset(ClosedOffset());
                    _root.Visibility = Visibility.Visible;
                }

                Animate(TargetOffset(), EasingMode.EaseOut, onCompleted: null);
            }
            else
            {
                Animate(ClosedOffset(), EasingMode.EaseIn, onCompleted: () =>
                {
                    if (!IsOpen)
                    {
                        _root.Visibility = Visibility.Hidden;
                    }
                });
            }
        }

        private void OnIsExpandedChanged()
        {
            if (_root is null || !IsLoaded || !IsOpen)
            {
                Snap();
                return;
            }

            Animate(TargetOffset(), IsExpanded ? EasingMode.EaseOut : EasingMode.EaseIn, onCompleted: null);
        }

        /// <summary>Jumps to the position for the current state, without animation.</summary>
        private void Snap()
        {
            if (_root is null)
            {
                return;
            }

            // Hidden (not Collapsed) keeps the layout size, so the slide distance is known before opening.
            _root.Visibility = IsOpen ? Visibility.Visible : Visibility.Hidden;
            SetOffset(TargetOffset());
        }

        private double TargetOffset()
        {
            if (!IsOpen)
            {
                return ClosedOffset();
            }

            return IsExpanded ? 0 : MinimizedOffset();
        }

        /// <summary>
        /// Moves the card (PART_Card, else the whole panel) just past the container edge, from wherever the panel sits
        /// (at the edge or centered). The tab sits beside the card, so it stays visible.
        /// </summary>
        private double MinimizedOffset()
        {
            var x = VisualTreeHelper.GetOffset(this).X; // layout position; the slide transform is on PART_Root, not on us
            var card = _card is not null && _root is not null && _card.IsDescendantOf(_root)
                ? _card.TransformToAncestor(_root).TransformBounds(new Rect(_card.RenderSize))
                : new Rect(0, 0, ActualWidth, ActualHeight);
            var containerWidth = _container?.ActualWidth ?? x + ActualWidth + Margin.Right;
            return Side == FlyoutSide.Right ? containerWidth - (x + card.Left) : -(x + card.Right);
        }

        private double ClosedOffset()
        {
            var offset = MinimizedOffset();
            return offset + (Side == FlyoutSide.Right ? ClosedExtraOffset : -ClosedExtraOffset);
        }

        private void SetOffset(double x)
        {
            _slide.BeginAnimation(TranslateTransform.XProperty, null);
            _slide.X = x;
        }

        private void Animate(double to, EasingMode easing, Action? onCompleted)
        {
            var duration = TryFindResource("FlyoutAnimationDuration") is Duration d ? d : new Duration(TimeSpan.FromMilliseconds(350));
            var animation = new DoubleAnimation(to, duration) { EasingFunction = new CubicEase { EasingMode = easing } };
            if (onCompleted is not null)
            {
                animation.Completed += (_, _) => onCompleted();
            }

            _slide.BeginAnimation(TranslateTransform.XProperty, animation);
        }
    }
}
