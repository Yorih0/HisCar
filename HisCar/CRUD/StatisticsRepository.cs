using System.Text.Json;

public class StatisticsRepository
{
    private readonly string _filePath;
    private List<Statistics> _statistics;

    public StatisticsRepository(string fileName)
    {
        string dataFolder = Path.Combine(AppContext.BaseDirectory, "Data");

        if (!Directory.Exists(dataFolder))
            Directory.CreateDirectory(dataFolder);

        _filePath = Path.Combine(dataFolder, fileName);

        if (!File.Exists(_filePath))
        {
            File.WriteAllText(_filePath, JsonSerializer.Serialize(new List<Statistics>(),
                new JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping }));
        }

        LoadData();
    }

    private void LoadData()
    {
        var json = File.ReadAllText(_filePath);
        _statistics = JsonSerializer.Deserialize<List<Statistics>>(json) ?? new List<Statistics>();
    }

    private void SaveData()
    {
        var json = JsonSerializer.Serialize(_statistics, new JsonSerializerOptions
        {
            WriteIndented = true,
            Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        });
        File.WriteAllText(_filePath, json);
    }

    public List<Statistics> GetAll() => _statistics.ToList();

    public Statistics? GetById(int id) => _statistics.FirstOrDefault(s => s.Id == id);

    public List<Statistics> GetByType(string type) =>
        _statistics.Where(s => s.Type == type).ToList();

    public Statistics? GetLatestByType(string type) =>
        _statistics.Where(s => s.Type == type)
                   .OrderByDescending(s => s.CreatedAt)
                   .FirstOrDefault();

    public void Add(Statistics statistics)
    {
        statistics.Id = _statistics.Any() ? _statistics.Max(s => s.Id) + 1 : 1;
        statistics.CreatedAt = DateTime.UtcNow;
        _statistics.Add(statistics);
        SaveData();
    }

    public void Delete(int id)
    {
        var statistics = GetById(id);
        if (statistics != null)
        {
            _statistics.Remove(statistics);
            SaveData();
        }
    }

    public void DeleteOlderThan(DateTime date)
    {
        var toDelete = _statistics.Where(s => s.CreatedAt < date).ToList();
        foreach (var stat in toDelete)
            _statistics.Remove(stat);

        SaveData();
    }
}