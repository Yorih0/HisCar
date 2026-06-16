using System.Text.Json;

public class FeedbackRepository
{
    private readonly string _filePath;
    private List<Feedback> _feedbacks;

    public FeedbackRepository(string fileName)
    {
        string dataFolder = Path.Combine(AppContext.BaseDirectory, "Data");

        if (!Directory.Exists(dataFolder))
            Directory.CreateDirectory(dataFolder);

        _filePath = Path.Combine(dataFolder, fileName);

        if (!File.Exists(_filePath))
        {
            File.WriteAllText(_filePath, JsonSerializer.Serialize(new List<Feedback>(),
                new JsonSerializerOptions { WriteIndented = true }));
        }

        LoadData();
    }

    private void LoadData()
    {
        var json = File.ReadAllText(_filePath);
        _feedbacks = JsonSerializer.Deserialize<List<Feedback>>(json) ?? new List<Feedback>();
    }

    private void SaveData()
    {
        var json = JsonSerializer.Serialize(_feedbacks, new JsonSerializerOptions
        {
            WriteIndented = true,
            Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        });
        File.WriteAllText(_filePath, json);
    }

    public List<Feedback> GetAll() => _feedbacks.ToList();

    public Feedback? GetById(int id) => _feedbacks.FirstOrDefault(f => f.Id == id);

    public List<Feedback> GetByUserId(int userId) =>
        _feedbacks.Where(f => f.UserId == userId).ToList();

    public List<Feedback> GetByType(string type) =>
        _feedbacks.Where(f => f.Type == type).ToList();

    public List<Feedback> GetByStatus(string status) =>
        _feedbacks.Where(f => f.Status == status).ToList();

    public List<Feedback> GetPending() =>
        _feedbacks.Where(f => f.Status == "pending").ToList();

    public void Add(Feedback feedback)
    {
        feedback.Id = _feedbacks.Any() ? _feedbacks.Max(f => f.Id) + 1 : 1;
        feedback.CreatedAt = DateTime.UtcNow;
        feedback.Status = "pending";
        _feedbacks.Add(feedback);
        SaveData();
    }

    public void UpdateStatus(int id, string status)
    {
        var feedback = GetById(id);
        if (feedback != null)
        {
            feedback.Status = status;
            SaveData();
        }
    }

    public void Delete(int id)
    {
        var feedback = GetById(id);
        if (feedback != null)
        {
            _feedbacks.Remove(feedback);
            SaveData();
        }
    }

    public Dictionary<string, int> GetStatisticsByType()
    {
        return _feedbacks.GroupBy(f => f.Type)
                        .ToDictionary(g => g.Key, g => g.Count());
    }

    public Dictionary<string, int> GetStatisticsByStatus()
    {
        return _feedbacks.GroupBy(f => f.Status)
                        .ToDictionary(g => g.Key, g => g.Count());
    }
}