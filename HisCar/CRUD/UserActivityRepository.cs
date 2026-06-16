using System.Text.Json;

public class UserActivityRepository
{
    private readonly string _filePath;
    private List<UserActivity> _activities;

    public UserActivityRepository(string fileName)
    {
        string dataFolder = Path.Combine(AppContext.BaseDirectory, "Data");

        if (!Directory.Exists(dataFolder))
            Directory.CreateDirectory(dataFolder);

        _filePath = Path.Combine(dataFolder, fileName);

        if (!File.Exists(_filePath))
        {
            File.WriteAllText(_filePath, JsonSerializer.Serialize(new List<UserActivity>(),
                new JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping }));
        }

        LoadData();
    }

    private void LoadData()
    {
        var json = File.ReadAllText(_filePath);
        _activities = JsonSerializer.Deserialize<List<UserActivity>>(json) ?? new List<UserActivity>();
    }

    private void SaveData()
    {
        var json = JsonSerializer.Serialize(_activities, new JsonSerializerOptions
        {
            WriteIndented = true,
            Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        });
        File.WriteAllText(_filePath, json);
    }

    public List<UserActivity> GetAll() => _activities.ToList();

    public UserActivity? GetById(int id) => _activities.FirstOrDefault(a => a.Id == id);

    public List<UserActivity> GetByUserId(int userId) =>
        _activities.Where(a => a.UserId == userId).ToList();

    public List<UserActivity> GetByAction(string action) =>
        _activities.Where(a => a.Action == action).ToList();

    public List<UserActivity> GetByDateRange(DateTime start, DateTime end) =>
        _activities.Where(a => a.CreatedAt >= start && a.CreatedAt <= end).ToList();

    public List<UserActivity> GetLatest(int userId, int count = 10) =>
        _activities.Where(a => a.UserId == userId)
                   .OrderByDescending(a => a.CreatedAt)
                   .Take(count)
                   .ToList();

    public void Add(UserActivity activity)
    {
        activity.Id = _activities.Any() ? _activities.Max(a => a.Id) + 1 : 1;
        activity.CreatedAt = DateTime.UtcNow;
        _activities.Add(activity);
        SaveData();
    }

    public void Delete(int id)
    {
        var activity = GetById(id);
        if (activity != null)
        {
            _activities.Remove(activity);
            SaveData();
        }
    }

    public void DeleteOldActivities(DateTime olderThan)
    {
        var toDelete = _activities.Where(a => a.CreatedAt < olderThan).ToList();
        foreach (var activity in toDelete)
            _activities.Remove(activity);

        SaveData();
    }

    public Dictionary<string, int> GetActivityStatistics(int userId)
    {
        return _activities.Where(a => a.UserId == userId)
                         .GroupBy(a => a.Action)
                         .ToDictionary(g => g.Key, g => g.Count());
    }
}