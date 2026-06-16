using System.Text.Json;

public class TestRepository
{
    private readonly string _filePath;
    private List<Test> _tests;

    public TestRepository(string fileName)
    {
        string dataFolder = Path.Combine(AppContext.BaseDirectory, "Data");

        if (!Directory.Exists(dataFolder))
            Directory.CreateDirectory(dataFolder);

        _filePath = Path.Combine(dataFolder, fileName);

        if (!File.Exists(_filePath))
        {
            File.WriteAllText(_filePath, JsonSerializer.Serialize(new List<Test>(),
                new JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping }));
        }

        LoadData();
    }

    private void LoadData()
    {
        var json = File.ReadAllText(_filePath);
        _tests = JsonSerializer.Deserialize<List<Test>>(json) ?? new List<Test>();
    }

    private void SaveData()
    {
        var json = JsonSerializer.Serialize(_tests, new JsonSerializerOptions
        {
            WriteIndented = true,
            Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        });
        File.WriteAllText(_filePath, json);
    }

    public List<Test> GetAll() => _tests.ToList();

    public Test? GetById(int id) => _tests.FirstOrDefault(t => t.Id == id);

    public List<Test> GetByAuthorId(int authorId) =>
        _tests.Where(t => t.AuthorId == authorId).ToList();

    public List<Test> GetByMaterialId(int materialId) =>
        _tests.Where(t => t.MaterialId == materialId).ToList();

    public List<Test> GetByStatus(string status) =>
        _tests.Where(t => t.Status == status).ToList();

    public List<Test> GetVerified() =>
        _tests.Where(t => t.Status == "verified").ToList();

    public List<Test> GetPending() =>
        _tests.Where(t => t.Status == "pending").ToList();

    public void Add(Test test)
    {
        test.Id = _tests.Any() ? _tests.Max(t => t.Id) + 1 : 1;
        test.CreatedAt = DateTime.UtcNow;
        test.UpdatedAt = DateTime.UtcNow;

        int questionId = 1;
        foreach (var question in test.Questions)
        {
            question.Id = questionId++;

            int optionId = 1;
            foreach (var option in question.Options)
            {
                option.Id = optionId++;
            }
        }

        _tests.Add(test);
        SaveData();
    }

    public void Update(Test test)
    {
        var existing = GetById(test.Id);
        if (existing != null)
        {
            existing.Title = test.Title;
            existing.Description = test.Description;
            existing.Questions = test.Questions;
            existing.PassingScore = test.PassingScore;
            existing.UpdatedAt = DateTime.UtcNow;
            SaveData();
        }
    }

    public void Delete(int id)
    {
        var test = GetById(id);
        if (test != null)
        {
            _tests.Remove(test);
            SaveData();
        }
    }

    public void Verify(int id)
    {
        var test = GetById(id);
        if (test != null)
        {
            test.Status = "verified";
            SaveData();
        }
    }

    public void Reject(int id)
    {
        var test = GetById(id);
        if (test != null)
        {
            test.Status = "rejected";
            SaveData();
        }
    }

    public int CalculateMaxPoints(int testId)
    {
        var test = GetById(testId);
        return test?.Questions.Sum(q => q.Points) ?? 0;
    }
}