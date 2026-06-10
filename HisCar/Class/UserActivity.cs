using System.Text.Json.Serialization;

public class UserActivity
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("user_id")]
    public int UserId { get; set; }

    [JsonPropertyName("action")]
    public string Action { get; set; } = string.Empty;

    [JsonPropertyName("material_id")]
    public int? MaterialId { get; set; }

    [JsonPropertyName("test_id")]
    public int? TestId { get; set; }

    [JsonPropertyName("score")]
    public int? Score { get; set; }

    [JsonPropertyName("created_at")]
    public DateTime CreatedAt { get; set; }
}

public enum UserAction
{
    ArticleAdded,
    TestPassed,
    CommentAdded,
    LikeAdded,
    FavoriteAdded
}