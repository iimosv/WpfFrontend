using System.Windows.Controls;
namespace WeighBridge.Views.UserControls
{
    // DataContext injected by MainViewModel.GetOrCreatePage()
    public partial class WeighingConsoleControl : UserControl
    {
        public WeighingConsoleControl() => InitializeComponent();

        private void TextBox_TextChanged(object sender, TextChangedEventArgs e)
        {

        }
    }
}
