using System.Windows;
using System.Windows.Controls;

namespace WeLoveTraining.Views.Dialogs
{
    public partial class PromptDialogView : UserControl
    {
        public PromptDialogView()
        {
            InitializeComponent();

            // Put the cursor in the text box as soon as the dialog opens.
            Loaded += (_, _) => InputBox.Focus();
        }
    }
}
