using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using WeighBridge.Models;
using WeighBridge.Repositories.Interfaces;

namespace WeighBridge.Repositories.Api
{
    public class ApiWeighmentRepository : IWeighmentRepository
    {
        private readonly HttpClient _http;
        private const string BaseUrl = "http://localhost:5101";

        public ApiWeighmentRepository()
        {
            _http = new HttpClient { BaseAddress = new Uri(BaseUrl) };
        }

        private void SetToken()
        {
            _http.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", AppState.Token);
        }

        public async Task<int> CountTodayAsync(string? type = null)
        {
            SetToken();
            var stats = await _http.GetFromJsonAsync<DashboardStats>("/api/dashboard/stats");
            if (stats is null) return 0;
            return type?.ToLower() switch
            {
                "import" => stats.ImportToday,
                "export" => stats.ExportToday,
                _ => stats.TotalToday
            };
        }

        public async Task<int> CountYesterdayAsync(string? type = null)
        {
            // Le backend n'a pas encore cet endpoint — retourne 0 pour l'instant
            return 0;
        }

        public async Task<double> GetUptimePctAsync()
        {
            SetToken();
            var stats = await _http.GetFromJsonAsync<DashboardStats>("/api/dashboard/stats");
            return 99.8; // valeur fixe pour l'instant
        }

        public async Task<List<ContainerTypeStat>> GetByTypeAndDirectionAsync()
        {
            SetToken();
            var result = await _http.GetFromJsonAsync<List<ContainerTypeStat>>("/api/dashboard/charts");
            return result ?? new List<ContainerTypeStat>();
        }

        public async Task<List<WeighmentModel>> GetRecentAsync(int count = 10)
        {
            SetToken();
            var result = await _http.GetFromJsonAsync<List<WeighmentModel>>("/api/weighing/history");
            return result?.Take(count).ToList() ?? new List<WeighmentModel>();
        }
    }

    // DTO pour désérialiser /api/dashboard/stats
    internal class DashboardStats
    {
        public int TotalToday { get; set; }
        public int ImportToday { get; set; }
        public int ExportToday { get; set; }
        public int CompletedToday { get; set; }
    }
}