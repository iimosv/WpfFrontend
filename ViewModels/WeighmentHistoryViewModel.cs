using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Collections.ObjectModel;
using WeighBridge.Models;
using WeighBridge.ViewModels.Base;

namespace WeighBridge.ViewModels
{
    public class WeighmentHistoryViewModel : BaseViewModel
    {
        private string _searchText = string.Empty;
        public string SearchText
        {
            get => _searchText;
            set { SetProperty(ref _searchText, value); ApplyFilter(); }
        }

        public ObservableCollection<WeighmentModel> AllRecords { get; } = new();
        public ObservableCollection<WeighmentModel> FilteredRecords { get; } = new();

        public RelayCommand ExportCsvCommand { get; }

        public WeighmentHistoryViewModel()
        {
            ExportCsvCommand = new RelayCommand(_ => ExportCsv());
            _ = RefreshAsync();
        }

        public async Task RefreshAsync() => await LoadFromBackendAsync();

        private async Task LoadFromBackendAsync()
        {
            try
            {
                using var http = new HttpClient();
                http.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", AppState.Token);

                var jsonOptions = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                jsonOptions.Converters.Add(new JsonStringEnumConverter());

                var records = await http.GetFromJsonAsync<List<WeighmentModel>>(
                    "http://localhost:5101/api/weighing/history", jsonOptions);

                if (records is null) return;

                AllRecords.Clear();
                foreach (var r in records)
                    AllRecords.Add(r);

                ApplyFilter();
            }
            catch { /* backend inaccessible */ }
        }

        private void ApplyFilter()
        {
            FilteredRecords.Clear();
            var q = SearchText.ToLower();
            foreach (var r in AllRecords)
                if (string.IsNullOrEmpty(q) ||
                    r.TicketNumber?.ToLower().Contains(q) == true ||
                    r.VehicleNumber?.ToLower().Contains(q) == true ||
                    r.DriverName?.ToLower().Contains(q) == true ||
                    r.ClientName?.ToLower().Contains(q) == true)
                    FilteredRecords.Add(r);
        }

        private void ExportCsv()
        {
            System.Windows.MessageBox.Show("CSV Export triggered.", "Export");
        }
    }
}