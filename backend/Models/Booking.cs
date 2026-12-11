using  System.Text.Json.Serialization;

namespace backend.Models;

public class BookingRequest
{
    [JsonPropertyName("tableId")]
    public long TableId { get; set; }

    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("phone")]
    public string Phone { get; set; } = "";

    [JsonPropertyName("bookingDate")]
    public DateTime BookingDate { get; set; }
}

public class Booking
{
    [JsonPropertyName("id")]
    public Guid Id { get; set; }

    [JsonPropertyName("table_id")]
    public long TableId { get; set; }

    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("phone")]
    public string Phone { get; set; } = "";

    [JsonPropertyName("booking_date")]
    public DateOnly BookingDate { get; set; }

    [JsonPropertyName("status")]
    public string Status { get; set; } = "pending"; 
    
    [JsonPropertyName("created_at")]
    public DateTime CreatedAt { get; set; }
}
public class BookingInsert
{
    [JsonPropertyName("table_id")]
    public long TableId { get; set; }

    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("phone")]
    public string Phone { get; set; } = "";

    [JsonPropertyName("booking_date")]
    public DateOnly BookingDate { get; set; }
}