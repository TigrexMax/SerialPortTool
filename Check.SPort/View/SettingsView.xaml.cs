using System.Text.RegularExpressions;
using System.Windows.Controls;
using System.Windows.Input;

namespace Check.SPort.View
{
    public partial class SettingsView : UserControl
    {
        public SettingsView()
        {
            InitializeComponent();
        }

        private void TxtIpAdress_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            e.Handled = !Regex.IsMatch(e.Text, @"[\d.]");
        }
    }
}
