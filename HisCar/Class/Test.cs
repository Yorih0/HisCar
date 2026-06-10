using System.Text.Json.Serialization;

public class TestOption
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("text")]
    public string Text { get; set; } = string.Empty;

    [JsonPropertyName("is_correct")]
    public bool? IsCorrect { get; set; }
}

public class TestQuestion
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("text")]
    public string Text { get; set; } = string.Empty;

    [JsonPropertyName("type")]
    public string Type { get; set; } = string.Empty; // "single_choice", "multiple_choice", "open_answer"

    [JsonPropertyName("options")]
    public List<TestOption> Options { get; set; } = new();

    [JsonPropertyName("explanation")]
    public string? Explanation { get; set; }

    [JsonPropertyName("points")]
    public int Points { get; set; }
}

public class Test
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("material_id")]
    public int MaterialId { get; set; }

    [JsonPropertyName("author_id")]
    public int AuthorId { get; set; }

    [JsonPropertyName("title")]
    public string Title { get; set; } = string.Empty;

    [JsonPropertyName("description")]
    public string Description { get; set; } = string.Empty;

    [JsonPropertyName("questions")]
    public List<TestQuestion> Questions { get; set; } = new();

    [JsonPropertyName("passing_score")]
    public int PassingScore { get; set; }

    [JsonPropertyName("created_at")]
    public DateTime CreatedAt { get; set; }

    [JsonPropertyName("updated_at")]
    public DateTime UpdatedAt { get; set; }

    [JsonPropertyName("status")]
    public string Status { get; set; } = string.Empty; // "pending", "verified", "rejected"
}

// Enum варианты
public enum QuestionType
{
    SingleChoice,
    MultipleChoice,
    OpenAnswer
}

public enum TestStatus
{
    Pending,
    Verified,
    Rejected
}