using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using WeighBridge.ViewModels.Base;

namespace WeighBridge.ViewModels
{
    public class ReportsViewModel : BaseViewModel
    {
        private string _reportType = "Daily Report";
        private string _period = "Current Period";
        private int _totalWeighments;
        private string _totalWeight = "0 MT";
        private string _averageWeight = "0 MT";
        private int _pending;

        public string ReportType { get => _reportType; set => SetProperty(ref _reportType, value); }
        public string Period { get => _period; set => SetProperty(ref _period, value); }

        public int TotalWeighments { get => _totalWeighments; set => SetProperty(ref _totalWeighments, value); }
        public string TotalWeight { get => _totalWeight; set => SetProperty(ref _totalWeight, value); }
        public string AverageWeight { get => _averageWeight; set => SetProperty(ref _averageWeight, value); }
        public int Pending { get => _pending; set => SetProperty(ref _pending, value); }

        public List<string> ReportTypes { get; } = new() { "Daily Report", "Weekly Report", "Monthly Report", "Custom Range" };
        public List<string> Periods { get; } = new() { "Current Period", "Last 7 Days", "Last 30 Days", "All Time" };

        public RelayCommand DownloadReportCommand { get; }

        public ReportsViewModel()
        {
            DownloadReportCommand = new RelayCommand(_ =>
                System.Windows.MessageBox.Show("Report download triggered.", "Download Report"));
            _ = LoadStatsAsync();
        }

        private async Task LoadStatsAsync()
        {
            try
            {
                using var http = new HttpClient();
                http.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", AppState.Token);

                var stats = await http.GetFromJsonAsync<DashboardStats>(
                    "http://localhost:5101/api/dashboard/stats");

                if (stats is null) return;

                TotalWeighments = stats.TotalToday;
                Pending = stats.TotalToday - stats.CompletedToday;
                TotalWeight = $"{stats.TotalTonnageToday:F2} MT";
                AverageWeight = stats.TotalToday > 0
                    ? $"{stats.TotalTonnageToday / stats.TotalToday:F2} MT"
                    : "0 MT";
            }
            catch { /* backend inaccessible */ }
        }

        private class DashboardStats
        {
            public int TotalToday { get; set; }
            public int CompletedToday { get; set; }
            public double TotalTonnageToday { get; set; }
        }
    }
}