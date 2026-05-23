using System.Windows.Controls;
namespace WeighBridge.Views.UserControls
{
    // DataContext injected by MainViewModel.GetOrCreatePage()
    public partial class WeighmentHistoryControl : UserControl
    {
        public WeighmentHistoryControl() => InitializeComponent();

        private void ComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {

        }
    }
}
