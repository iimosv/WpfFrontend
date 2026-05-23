using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using WeighBridge.ViewModels.Base;
using System.IO;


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
        private DateTime? _fromDate;
        private DateTime? _toDate;
        private string? _operationType;

        public string ReportType { get => _reportType; set => SetProperty(ref _reportType, value); }
        public string Period { get => _period; set => SetProperty(ref _period, value); }

        public int TotalWeighments { get => _totalWeighments; set => SetProperty(ref _totalWeighments, value); }
        public string TotalWeight { get => _totalWeight; set => SetProperty(ref _totalWeight, value); }
        public string AverageWeight { get => _averageWeight; set => SetProperty(ref _averageWeight, value); }
        public int Pending { get => _pending; set => SetProperty(ref _pending, value); }

        public DateTime? FromDate { get => _fromDate; set => SetProperty(ref _fromDate, value); }
        public DateTime? ToDate { get => _toDate; set => SetProperty(ref _toDate, value); }
        public string? OperationType { get => _operationType; set => SetProperty(ref _operationType, value); }

        public List<string> ReportTypes { get; } = new() { "Daily Report", "Weekly Report", "Monthly Report", "Custom Range" };
        public List<string> Periods { get; } = new() { "Current Period", "Last 7 Days", "Last 30 Days", "All Time" };
        public List<string> OperationTypes { get; } = new() { "All", "Import", "Export" };

        public RelayCommand DownloadExcelCommand { get; }
        public RelayCommand DownloadPdfCommand { get; }

        public ReportsViewModel()
        {
            DownloadExcelCommand = new RelayCommand(async _ => await DownloadReportAsync("excel"));
            DownloadPdfCommand = new RelayCommand(async _ => await DownloadReportAsync("pdf"));
            _ = LoadStatsAsync();
        }

        private async Task DownloadReportAsync(string format)
        {
            try
            {
                using var http = new HttpClient();
                http.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", AppState.Token);

                // Build query parameters
                var queryParams = new List<string>();
                if (FromDate.HasValue)
                    queryParams.Add($"from={FromDate.Value:yyyy-MM-dd}");
                if (ToDate.HasValue)
                    queryParams.Add($"to={ToDate.Value:yyyy-MM-dd}");
                if (!string.IsNullOrEmpty(OperationType) && OperationType != "All")
                    queryParams.Add($"type={OperationType}");

                var queryString = queryParams.Any() ? $"?{string.Join("&", queryParams)}" : "";
                var url = $"http://localhost:5101/api/weighing/export/{format}{queryString}";

                var response = await http.GetAsync(url);

                if (!response.IsSuccessStatusCode)
                {
                    System.Windows.MessageBox.Show($"Failed to download {format.ToUpper()} report", "Error");
                    return;
                }

                var fileBytes = await response.Content.ReadAsByteArrayAsync();
                var fileName = $"WeighingReport_{DateTime.Now:yyyyMMdd_HHmmss}.{format}";
                var tempFilePath = Path.Combine(Path.GetTempPath(), fileName);
                await File.WriteAllBytesAsync(tempFilePath, fileBytes);

                // Auto-open the file
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                {
                    FileName = tempFilePath,
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show($"Error downloading report: {ex.Message}", "Error");
            }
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