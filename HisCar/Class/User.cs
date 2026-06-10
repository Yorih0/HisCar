using System.Text.Json.Serialization;

public class UserPreferences
{
    [JsonPropertyName("theme")]
    public string? Theme { get; set; }
}

public class User
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("login")]
    public string Login { get; set; } = string.Empty;

    [JsonPropertyName("email")]
    public string Email { get; set; } = string.Empty;

    [JsonPropertyName("password_hash")]
    public string PasswordHash { get; set; } = string.Empty;

    [JsonPropertyName("role")]
    public string Role { get; set; } = string.Empty;

    [JsonPropertyName("created_at")]
    public DateTime CreatedAt { get; set; }

    [JsonPropertyName("favorites")]
    public List<int> Favorites { get; set; } = new();

    [JsonPropertyName("preferences")]
    public UserPreferences Preferences { get; set; } = new();
}

public enum UserRole
{
    Admin,
    User
}