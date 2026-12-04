using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace WeLoveTraining.Views.Pages
{
    public partial class PlaygroundView : UserControl
    {
        public PlaygroundView()
        {
            InitializeComponent();
        }

        // The search box gets the cursor as soon as the magnifying glass opens it.
        private void SearchBox_IsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            if (e.NewValue is true)
            {
                Keyboard.Focus((IInputElement)sender);
            }
        }
    }
}
