using System.Text.Json.Serialization;

namespace backend.Models;

public class VipTable
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("capacity")]
    public int Capacity { get; set; }

    [JsonPropertyName("zone")]
    public string Zone { get; set; } = "";

    [JsonPropertyName("active")]
    public bool Active { get; set; } = true;

    [JsonPropertyName("created_at")]
    public DateTime CreatedAt { get; set; }
}
public class VipTableCreate
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("capacity")]
    public int Capacity { get; set; }

    [JsonPropertyName("zone")]
    public string Zone { get; set; } = "Main floor";
}