using System.Text.Json.Serialization;

public class TechnicalSpecs
{
    [JsonPropertyName("engine")]
    public string Engine { get; set; } = string.Empty;

    [JsonPropertyName("power")]
    public string Power { get; set; } = string.Empty;

    [JsonPropertyName("top_speed")]
    public string TopSpeed { get; set; } = string.Empty;

    [JsonPropertyName("weight")]
    public string Weight { get; set; } = string.Empty;
}

public class Material
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("type_id")]
    public int TypeId { get; set; }

    [JsonPropertyName("author_id")]
    public int AuthorId { get; set; }

    [JsonPropertyName("category_ids")]
    public List<int> CategoryIds { get; set; } = new();

    [JsonPropertyName("typebody_id")]
    public int TypebodyId { get; set; }

    [JsonPropertyName("likes_by")]
    public List<int> LikesBy { get; set; } = new();
    [JsonPropertyName("dislikes_by")]
    public List<int> DisLikesBy { get; set; } = new();

    [JsonPropertyName("test_id")]
    public int TestId { get; set; }

    [JsonPropertyName("title")]
    public string Title { get; set; } = string.Empty;

    [JsonPropertyName("content")]
    public string Content { get; set; } = string.Empty;

    [JsonPropertyName("image_urls")]
    public List<string> ImageUrls { get; set; } = new();

    [JsonPropertyName("video_urls")]
    public List<string> VideoUrls { get; set; } = new();

    [JsonConverter(typeof(JsonStringEnumConverter))]
    [JsonPropertyName("status")]
    public MaterialStatus Status { get; set; } = MaterialStatus.Pending;

    [JsonPropertyName("views")]
    public int Views { get; set; }

    [JsonPropertyName("created_at")]
    public DateTime CreatedAt { get; set; }

    [JsonPropertyName("updated_at")]
    public DateTime UpdatedAt { get; set; }

    // Специфичные поля для автомобилей (опциональны)
    [JsonPropertyName("manufacturer")]
    public string? Manufacturer { get; set; }

    [JsonPropertyName("year")]
    public int? Year { get; set; }

    [JsonPropertyName("technical_specs")]
    public TechnicalSpecs? TechnicalSpecs { get; set; }

    [JsonPropertyName("movies")]
    public List<string>? Movies { get; set; }
}

// Enum варианты
public enum MaterialStatus
{
    Pending,
    Verified,
    Rejected
}