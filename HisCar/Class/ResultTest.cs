using System.Text.Json.Serialization;

public class TestAnswer
{
    [JsonPropertyName("question_id")]
    public int QuestionId { get; set; }

    [JsonPropertyName("selected_options")]
    public List<int> SelectedOptions { get; set; } = new();

    [JsonPropertyName("is_correct")]
    public bool IsCorrect { get; set; }
}

public class ResultTest
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("user_id")]
    public int UserId { get; set; }

    [JsonPropertyName("test_id")]
    public int TestId { get; set; }

    [JsonPropertyName("score")]
    public int Score { get; set; }

    [JsonPropertyName("points_earned")]
    public int PointsEarned { get; set; }

    [JsonPropertyName("total_points")]
    public int TotalPoints { get; set; }

    [JsonPropertyName("answers")]
    public List<TestAnswer> Answers { get; set; } = new();

    [JsonPropertyName("passed")]
    public bool Passed { get; set; }

    [JsonPropertyName("completed_at")]
    public DateTime CompletedAt { get; set; }
}