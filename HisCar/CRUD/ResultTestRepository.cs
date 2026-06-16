using System.Text.Json;

public class ResultTestRepository
{
    private readonly string _filePath;
    private List<ResultTest> _results;

    public ResultTestRepository(string fileName)
    {
        string dataFolder = Path.Combine(AppContext.BaseDirectory, "Data");

        if (!Directory.Exists(dataFolder))
            Directory.CreateDirectory(dataFolder);

        _filePath = Path.Combine(dataFolder, fileName);

        if (!File.Exists(_filePath))
        {
            File.WriteAllText(_filePath, JsonSerializer.Serialize(new List<ResultTest>(),
                new JsonSerializerOptions { WriteIndented = true }));
        }

        LoadData();
    }

    private void LoadData()
    {
        var json = File.ReadAllText(_filePath);
        _results = JsonSerializer.Deserialize<List<ResultTest>>(json) ?? new List<ResultTest>();
    }

    private void SaveData()
    {
        var json = JsonSerializer.Serialize(_results, new JsonSerializerOptions
        {
            WriteIndented = true,
            Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        });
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

    public double GetAveragePointsPercentage(int testId)
    {
        var testResults = GetByTestId(testId);
        if (!testResults.Any()) return 0;

        return testResults.Average(r => (double)r.PointsEarned / r.TotalPoints * 100);
    }

    // ДОБАВЛЕНИЕ результата теста
    public void Add(ResultTest result)
    {
        result.Id = _results.Any() ? _results.Max(r => r.Id) + 1 : 1;
        result.CompletedAt = DateTime.UtcNow;

        // Passed определяется на основе процента правильных ответов
        // Можно использовать Score (в процентах) или PointsEarned/TotalPoints
        result.Passed = result.Score >= 70; // Или result.PointsEarned >= (result.TotalPoints * 0.7)

        _results.Add(result);
        SaveData();
    }

    // ОБНОВЛЕНИЕ результата теста
    public void Update(ResultTest result)
    {
        var existing = GetById(result.Id);
        if (existing != null)
        {
            existing.Score = result.Score;
            existing.PointsEarned = result.PointsEarned;
            existing.TotalPoints = result.TotalPoints;
            existing.Answers = result.Answers;
            existing.Passed = result.Score >= 70;
            existing.CompletedAt = DateTime.UtcNow;
            SaveData();
        }
    }

    // ОБНОВЛЕНИЕ только оценки
    public void UpdateScore(int id, int newScore, int newPointsEarned = 0)
    {
        var result = GetById(id);
        if (result != null)
        {
            result.Score = newScore;
            if (newPointsEarned > 0)
                result.PointsEarned = newPointsEarned;
            result.Passed = newScore >= 70;
            SaveData();
        }
    }

    // УДАЛЕНИЕ результата по ID
    public void Delete(int id)
    {
        var result = GetById(id);
        if (result != null)
        {
            _results.Remove(result);
            SaveData();
        }
    }

    // УДАЛЕНИЕ всех результатов пользователя
    public void DeleteByUserId(int userId)
    {
        var userResults = GetByUserId(userId);
        foreach (var result in userResults)
        {
            _results.Remove(result);
        }
        SaveData();
    }

    // УДАЛЕНИЕ всех результатов для конкретного теста
    public void DeleteByTestId(int testId)
    {
        var testResults = GetByTestId(testId);
        foreach (var result in testResults)
        {
            _results.Remove(result);
        }
        SaveData();
    }

    // УДАЛЕНИЕ старых результатов
    public void DeleteOlderThan(DateTime date)
    {
        var toDelete = _results.Where(r => r.CompletedAt < date).ToList();
        foreach (var result in toDelete)
        {
            _results.Remove(result);
        }
        SaveData();
    }

    // ПОЛУЧЕНИЕ лучших результатов
    public List<ResultTest> GetTopScores(int testId, int count = 10) =>
        _results.Where(r => r.TestId == testId)
                .OrderByDescending(r => r.Score)
                .ThenByDescending(r => r.PointsEarned)
                .Take(count)
                .ToList();

    // ПОЛУЧЕНИЕ статистики по тестам
    public Dictionary<int, int> GetTestPassStatistics()
    {
        return _results.GroupBy(r => r.TestId)
                      .ToDictionary(g => g.Key, g => g.Count(r => r.Passed));
    }

    // ДЕТАЛЬНАЯ статистика по тестам
    public Dictionary<int, TestStats> GetDetailedTestStatistics()
    {
        return _results.GroupBy(r => r.TestId)
                      .ToDictionary(g => g.Key, g => new TestStats
                      {
                          TotalAttempts = g.Count(),
                          PassedCount = g.Count(r => r.Passed),
                          FailedCount = g.Count(r => !r.Passed),
                          AverageScore = g.Average(r => r.Score),
                          AveragePointsEarned = g.Average(r => r.PointsEarned),
                          MaxScore = g.Max(r => r.Score),
                          MinScore = g.Min(r => r.Score),
                          BestResult = g.OrderByDescending(r => r.Score).FirstOrDefault()
                      });
    }

    // ПОЛУЧЕНИЕ результатов пользователя за период
    public List<ResultTest> GetUserResultsByDateRange(int userId, DateTime start, DateTime end) =>
        _results.Where(r => r.UserId == userId && r.CompletedAt >= start && r.CompletedAt <= end)
                .OrderByDescending(r => r.CompletedAt)
                .ToList();

    // ПОЛУЧЕНИЕ последних N результатов пользователя
    public List<ResultTest> GetLatestUserResults(int userId, int count = 10) =>
        _results.Where(r => r.UserId == userId)
                .OrderByDescending(r => r.CompletedAt)
                .Take(count)
                .ToList();

    // ПРОВЕРКА, проходил ли пользователь тест
    public bool HasUserPassedTest(int userId, int testId)
    {
        var result = GetUserTestResult(userId, testId);
        return result != null && result.Passed;
    }

    // ПОЛУЧЕНИЕ лучшего результата пользователя для теста
    public ResultTest? GetBestUserResultForTest(int userId, int testId)
    {
        return _results.Where(r => r.UserId == userId && r.TestId == testId)
                       .OrderByDescending(r => r.Score)
                       .FirstOrDefault();
    }

    // ПОЛУЧЕНИЕ количества уникальных пользователей, прошедших тест
    public int GetUniqueUsersCountForTest(int testId)
    {
        return _results.Where(r => r.TestId == testId)
                       .Select(r => r.UserId)
                       .Distinct()
                       .Count();
    }
}

// Класс для детальной статистики
public class TestStats
{
    public int TotalAttempts { get; set; }
    public int PassedCount { get; set; }
    public int FailedCount { get; set; }
    public double AverageScore { get; set; }
    public double AveragePointsEarned { get; set; }
    public double MaxScore { get; set; }
    public double MinScore { get; set; }
    public ResultTest? BestResult { get; set; }
    public double PassRate => TotalAttempts > 0 ? (double)PassedCount / TotalAttempts * 100 : 0;
}