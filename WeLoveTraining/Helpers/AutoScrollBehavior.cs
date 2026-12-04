using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;

namespace WeLoveTraining.Helpers
{
    /// <summary>
    /// Attached behavior: a <see cref="ListBox"/> with <c>helpers:AutoScrollBehavior.Enabled="True"</c> scrolls to its last item
    /// whenever an item is added, so the newest line of a log is always in view.
    /// </summary>
    public static class AutoScrollBehavior
    {
        public static readonly DependencyProperty EnabledProperty = DependencyProperty.RegisterAttached(
            "Enabled", typeof(bool), typeof(AutoScrollBehavior), new PropertyMetadata(false, OnEnabledChanged));

        /// <summary>Set once the list's collection is being watched, so a second Loaded (page shown again) does not watch it twice.</summary>
        private static readonly DependencyProperty IsHookedProperty = DependencyProperty.RegisterAttached(
            "IsHooked", typeof(bool), typeof(AutoScrollBehavior), new PropertyMetadata(false));

        public static bool GetEnabled(DependencyObject obj) => (bool)obj.GetValue(EnabledProperty);

        public static void SetEnabled(DependencyObject obj, bool value) => obj.SetValue(EnabledProperty, value);

        private static void OnEnabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is not ListBox listBox)
            {
                return;
            }

            if ((bool)e.NewValue)
            {
                listBox.Loaded += OnLoaded;
            }
            else
            {
                listBox.Loaded -= OnLoaded;
            }
        }

        private static void OnLoaded(object sender, RoutedEventArgs e)
        {
            if (sender is not ListBox listBox || (bool)listBox.GetValue(IsHookedProperty))
            {
                return;
            }

            if (listBox.Items is INotifyCollectionChanged items)
            {
                listBox.SetValue(IsHookedProperty, true);
                items.CollectionChanged += (_, args) =>
                {
                    if (args.Action == NotifyCollectionChangedAction.Add && listBox.Items.Count > 0)
                    {
                        listBox.ScrollIntoView(listBox.Items[listBox.Items.Count - 1]);
                    }
                };
            }
        }
    }
}