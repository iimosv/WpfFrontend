using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using WeighBridge.Models;

namespace WeighBridge.Services
{
    public class ApiWeighmentService : IWeighmentService
    {
        private readonly HttpClient _http;
        private const string BaseUrl = "http://localhost:5101";

        public ApiWeighmentService()
        {
            _http = new HttpClient { BaseAddress = new Uri(BaseUrl) };
        }

        private void SetToken()
        {
            _http.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", AppState.Token);
        }

        public async Task<List<WeighmentModel>> GetAllWeighmentsAsync()
        {
            SetToken();
            var result = await _http.GetFromJsonAsync<List<WeighmentModel>>("/api/dual-container/today");
            return result ?? new List<WeighmentModel>();
        }

        public async Task<WeighmentModel?> GetWeighmentByTicketAsync(string ticketNumber)
        {
            SetToken();
            return await _http.GetFromJsonAsync<WeighmentModel>($"/api/dual-container/{ticketNumber}");
        }

        public async Task<bool> SaveWeighmentAsync(WeighmentModel weighment)
        {
            SetToken();
            var response = await _http.PostAsJsonAsync("/api/dual-container/start", weighment);
            return response.IsSuccessStatusCode;
        }

        public async Task<bool> UpdateWeighmentAsync(WeighmentModel weighment)
        {
            SetToken();
            var response = await _http.PostAsJsonAsync($"/api/dual-container/{weighment.TicketNumber}/weighing-2", weighment);
            return response.IsSuccessStatusCode;
        }

        public async Task<bool> DeleteWeighmentAsync(string ticketNumber)
        {
            SetToken();
            var response = await _http.PostAsJsonAsync($"/api/dual-container/{ticketNumber}/cancel", new { });
            return response.IsSuccessStatusCode;
        }
    }
}