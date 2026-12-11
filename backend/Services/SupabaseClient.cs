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

    public async Task<TResponse?> PostAsync<TRequest, TResponse>(
    string path, TRequest body, CancellationToken ct = default)
{
    var response = await _httpClient.PostAsJsonAsync(path, body, ct);

    Console.WriteLine($"Supabase POST {path} response: {(int)response.StatusCode} {response.StatusCode}");
    if (!response.IsSuccessStatusCode)
    {
        var errorBody = await response.Content.ReadAsStringAsync(ct);

        // 409 Conflict = unique constraint violation (double-booking)
        if (response.StatusCode == System.Net.HttpStatusCode.Conflict)
        {
            throw new BookingConflictException(errorBody);
        }

        throw new HttpRequestException(
            $"Supabase POST {path} failed: {(int)response.StatusCode} " +
            $"{response.StatusCode} — {errorBody}");
    }

    // Supabase returns an array with one element on insert
    var data = await response.Content
        .ReadFromJsonAsync<List<TResponse>>(cancellationToken: ct);

    return data != null && data.Count > 0 ? data[0] : default;
}
}

