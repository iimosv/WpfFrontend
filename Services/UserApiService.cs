using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using WeighBridge.Services.DTOs;

namespace WeighBridge.Services
{
    public class UserApiService : IUserApiService
    {
        private readonly HttpClient _http;
        private const string BaseUrl = "http://localhost:5101";

        private readonly JsonSerializerOptions _jsonOptions = new()
        {
            PropertyNameCaseInsensitive = true
        };

        public UserApiService()
        {
            _http = new HttpClient { BaseAddress = new Uri(BaseUrl) };
        }

        // ── Ajoute le token avant chaque appel ────────────────
        private void AttachToken()
        {
            var token = AppState.Token;
            if (!string.IsNullOrEmpty(token))
                _http.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", token);
        }

        public async Task<List<AppUserDto>> GetAllUsersAsync()
        {
            AttachToken();
            var response = await _http.GetAsync("/api/users");
            if (!response.IsSuccessStatusCode) return new();
            var json = await response.Content.ReadAsStringAsync();
            return JsonSerializer.Deserialize<List<AppUserDto>>(json, _jsonOptions) ?? new();
        }

        public async Task<bool> CreateUserAsync(CreateAppUserDto dto)
        {
            try
            {
                AttachToken();
                var json = JsonSerializer.Serialize(dto);
                var content = new StringContent(json, Encoding.UTF8, "application/json");
                var response = await _http.PostAsync("/api/users", content);
                return response.IsSuccessStatusCode;
            }
            catch (HttpRequestException ex)
            {
                System.Diagnostics.Debug.WriteLine($"Backend connection error: {ex.Message}");
                return false;
            }
        }

        public async Task<bool> ToggleActiveAsync(string userId)
        {
            AttachToken();
            var response = await _http.PostAsync($"/api/users/{userId}/toggle", null);
            return response.IsSuccessStatusCode;
        }

        public async Task<bool> ResetPasswordAsync(string userId, string newPassword)
        {
            AttachToken();
            var dto = new { NewPassword = newPassword };
            var content = new StringContent(
                JsonSerializer.Serialize(dto), Encoding.UTF8, "application/json");
            var response = await _http.PostAsync(
                $"/api/users/{userId}/reset-password", content);
            return response.IsSuccessStatusCode;
        }
    }
}