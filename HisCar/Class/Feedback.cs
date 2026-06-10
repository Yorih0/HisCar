using System.Text.Json.Serialization;

public class Feedback
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("user_id")]
    public int UserId { get; set; }

    [JsonPropertyName("content")]
    public string Content { get; set; } = string.Empty;

    [JsonPropertyName("type")]
    public string Type { get; set; } = string.Empty; // "suggestion", "bug_report", "comment"

    [JsonPropertyName("status")]
    public string Status { get; set; } = string.Empty; // "pending", "resolved", "rejected"

    [JsonPropertyName("created_at")]
    public DateTime CreatedAt { get; set; }
}

// Enum варианты (рекомендуется)
public enum FeedbackType
{
    Suggestion,
    BugReport,
    Comment
}

public enum FeedbackStatus
{
    Pending,
    Resolved,
    Rejected
}