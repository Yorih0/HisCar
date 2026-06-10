using System.Text.Json;

public class ResultTestRepository
{
    private readonly string _filePath;
    private List<ResultTest> _results;

    public ResultTestRepository(string filePath)
    {
        _filePath = filePath;
        LoadData();
    }

    private void LoadData()
    {
        var json = File.ReadAllText(_filePath);
        _results = JsonSerializer.Deserialize<List<ResultTest>>(json) ?? new List<ResultTest>();
    }

    private void SaveData()
    {
        var json = JsonSerializer.Serialize(_results, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(_filePath, json);
    }

    public List<ResultTest> GetAll() => _results.ToList();

    public ResultTest? GetById(int id) => _results.FirstOrDefault(r => r.Id == id);

    public List<ResultTest> GetByUserId(int userId) =>
        _results.Where(r => r.UserId == userId).ToList();

    public List<ResultTest> GetByTestId(int testId) =>
        _results.Where(r => r.TestId == testId).ToList();

    public ResultTest? GetUserTestResult(int userId, int testId) =>
        _results.FirstOrDefault(r => r.UserId == userId && r.TestId == testId);

    public List<ResultTest> GetPassedTests() =>
        _results.Where(r => r.Passed).ToList();

    public List<ResultTest> GetFailedTests() =>
        _results.Where(r => !r.Passed).ToList();

    public double GetAverageScoreForTest(int testId)
    {
        var testResults = GetByTestId(testId);
        return testResults.Any() ? testResults.Average(r => r.Score) : 0;
    }

    public void Add(ResultTest result)
    {
        result.Id = _results.Any() ? _results.Max(r => r.Id) + 1 : 1;
        result.CompletedAt = DateTime.UtcNow;
        result.Passed = result.Score >= 70; // или передавать passing_score из теста
        _results.Add(result);
        SaveData();
    }

    public List<ResultTest> GetTopScores(int testId, int count = 10) =>
        _results.Where(r => r.TestId == testId)
                .OrderByDescending(r => r.Score)
                .Take(count)
                .ToList();

    public Dictionary<int, int> GetTestPassStatistics()
    {
        return _results.GroupBy(r => r.TestId)
                      .ToDictionary(g => g.Key, g => g.Count(r => r.Passed));
    }
}