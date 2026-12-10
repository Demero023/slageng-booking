using System.Net.Http.Json;
using System.Net.Http.Json;

namespace backend.Services;

public class SupabaseClient
{
    private readonly HttpClient _httpClient;

    public SupabaseClient(HttpClient httpClient, IConfiguration configuration)
    {
        var supabase = configuration.GetSection("Supabase");
        var url = supabase["Url"] ?? throw new InvalidOperationException("Supabase URL is not configured.");
        var key = supabase["ServiceRoleKey"] ?? throw new InvalidOperationException("Supabase Key is not configured.");

        _httpClient = httpClient;
        _httpClient.BaseAddress = new Uri(url.TrimEnd('/') + "/");
        _httpClient.DefaultRequestHeaders.Add("apikey", key);
        _httpClient.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", key);
    }

    public async Task<List<T>> GetAsync<T>(string path, CancellationToken ct = default)
{
    var response = await _httpClient.GetAsync(path, ct);

    if (!response.IsSuccessStatusCode)
    {
        var body = await response.Content.ReadAsStringAsync(ct);
        throw new HttpRequestException(
            $"Supabase GET {path} failed: {(int)response.StatusCode} {response.StatusCode} — {body}");
    }

    var data = await response.Content.ReadFromJsonAsync<List<T>>(cancellationToken: ct);
    return data ?? new List<T>();
}
}