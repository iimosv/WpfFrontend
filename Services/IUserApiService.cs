using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using WeighBridge;
using WeighBridge.Services;
using WeighBridge.Services.DTOs;

public class UserApiService : IUserApiService
{
    private readonly HttpClient _http;
    private const string BaseUrl = "http://localhost:5101";

    public UserApiService()
    {
        _http = new HttpClient { BaseAddress = new Uri(BaseUrl) };
    }

    // ← attache le token JWT à chaque requête
    private void AttachToken()
    {
        _http.DefaultRequestHeaders.Authorization = null;
        if (!string.IsNullOrEmpty(AppState.Token))
            _http.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", AppState.Token);
    }

    public async Task<List<AppUserDto>> GetAllUsersAsync()
    {
        AttachToken();
        var response = await _http.GetAsync("/api/users");
        if (!response.IsSuccessStatusCode) return new();
        var json = await response.Content.ReadAsStringAsync();
        return JsonSerializer.Deserialize<List<AppUserDto>>(json,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? new();
    }

    public async Task<bool> CreateUserAsync(CreateAppUserDto dto)
    {
        AttachToken();
        var json = JsonSerializer.Serialize(dto);
        var content = new StringContent(json, Encoding.UTF8, "application/json");
        var response = await _http.PostAsync("/api/users", content);
        return response.IsSuccessStatusCode;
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

// ✅ APRÈS
public interface IUserApiService
{
    Task<List<AppUserDto>> GetAllUsersAsync();
    Task<bool> CreateUserAsync(CreateAppUserDto dto);
    Task<bool> ToggleActiveAsync(string userId);
    Task<bool> ResetPasswordAsync(string userId, string newPassword);
}