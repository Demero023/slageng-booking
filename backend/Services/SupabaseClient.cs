using System.Net.Http.Json;
using System.Text.Json;

namespace backend.Services;

public class BookingConflictException : Exception
{
    public BookingConflictException(string message) : base(message) { }
}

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
        _httpClient.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", key);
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

    public async Task<TResponse?> PostAsync<TRequest, TResponse>(
        string path, TRequest body, CancellationToken ct = default)
    {
        // Build the request manually so we can attach the Prefer header
        var request = new HttpRequestMessage(HttpMethod.Post, path)
        {
            Content = JsonContent.Create(body)
        };
        request.Headers.Add("Prefer", "return=representation");

        var response = await _httpClient.SendAsync(request, ct);

        Console.WriteLine($"Supabase POST {path} response: {(int)response.StatusCode} {response.StatusCode}");

        if (!response.IsSuccessStatusCode)
        {
            var errorBody = await response.Content.ReadAsStringAsync(ct);
            Console.WriteLine($">>> ERROR BODY: {errorBody}");

            // 409 Conflict = unique constraint violation (double-booking)
            if (response.StatusCode == System.Net.HttpStatusCode.Conflict)
            {
                throw new BookingConflictException(errorBody);
            }

            throw new HttpRequestException(
                $"Supabase POST {path} failed: {(int)response.StatusCode} " +
                $"{response.StatusCode} — {errorBody}");
        }

        // Read raw body first so we can inspect it and handle empty responses
        var raw = await response.Content.ReadAsStringAsync(ct);
        Console.WriteLine($">>> RESPONSE BODY: {raw}");

        if (string.IsNullOrWhiteSpace(raw))
        {
            // Supabase returned no body — insert succeeded but nothing to return
            throw new HttpRequestException(
                $"Supabase POST {path} returned empty body. Add 'Prefer: return=representation' header.");
        }

        var data = JsonSerializer.Deserialize<List<TResponse>>(
            raw,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

        return data != null && data.Count > 0 ? data[0] : default;
    }

    public async Task<TResponse?> PatchAsync<TRequest, TResponse>(
    string path, TRequest body, CancellationToken ct = default)
{
    var request = new HttpRequestMessage(HttpMethod.Patch, path)
    {
        Content = JsonContent.Create(body)
    };
    request.Headers.Add("Prefer", "return=representation");

    var response = await _httpClient.SendAsync(request, ct);

    Console.WriteLine($"Supabase PATCH {path} response: {(int)response.StatusCode} {response.StatusCode}");

    if (!response.IsSuccessStatusCode)
    {
        var errorBody = await response.Content.ReadAsStringAsync(ct);
        Console.WriteLine($">>> PATCH ERROR BODY: {errorBody}");
        throw new HttpRequestException(
            $"Supabase PATCH {path} failed: {(int)response.StatusCode} " +
            $"{response.StatusCode} — {errorBody}");
    }

    var raw = await response.Content.ReadAsStringAsync(ct);
    if (string.IsNullOrWhiteSpace(raw))
        return default;

    var data = JsonSerializer.Deserialize<List<TResponse>>(
        raw,
        new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

    return data != null && data.Count > 0 ? data[0] : default;
}
}