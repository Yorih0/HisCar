using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Text.Json;

namespace HisCar.Pages;

public class ProfileModel : PageModel
{
    public bool IsAuthenticated { get; set; }
    public User? User { get; set; }
    public List<Material> Favorites { get; set; } = new();
    public List<Material> Authored { get; set; } = new();
    public Dictionary<int, List<Test>> MaterialTests { get; set; } = new();
    public Dictionary<int, ResultStats> MaterialTestStats { get; set; } = new();
    public bool IsOwner { get; set; }
    public UserStats Stats { get; set; } = new();
    public List<Test> AllUserTests { get; set; } = new();

    // Для старых графиков (оставлены для совместимости, если они где-то используются)
    public List<string> ActivityLabels { get; set; } = new();
    public List<int> ActivityData { get; set; } = new();
    public List<string> TestTitles { get; set; } = new();
    public List<double> TestScores { get; set; } = new();
    public List<string> MaterialTitles { get; set; } = new();
    public List<int> MaterialViews { get; set; } = new();

    // Новые свойства для отчётности
    public string ReportPeriod { get; set; } = "week";
    public string ReportType { get; set; } = "categories";
    public DateTime? ReportDateFrom { get; set; }
    public DateTime? ReportDateTo { get; set; }
    public object ReportChartData { get; set; } = new { };

    [TempData]
    public string? PopupMessage { get; set; }

    // Вспомогательная структура для формирования активности пользователей в отчётах
    private record UserActivityEntry(User User, int Materials, int Tests, int Comments);

    public IActionResult OnGet(int? id, string period = "week", string reportType = "categories", string dateFrom = null, string dateTo = null)
    {
        var token = Request.Cookies["jwt"];
        var currentId = 0;
        if (!string.IsNullOrEmpty(token))
        {
            currentId = Manager.JwtService.GetUserId(token) ?? 0;
        }
        
        int viewId = id ?? currentId;
        if (viewId == 0)
        {
            PopupMessage = "Нужно войти в систему";
            return RedirectToPage("/Index");
        }

        try
        {
            User = Manager.UserRepository.GetById(viewId);
            if (User == null)
            {
                PopupMessage = "Пользователь не найден";
                return RedirectToPage("/Index");
            }
        }
        catch
        {
            PopupMessage = "Пользователь не найден";
            return RedirectToPage("/Index");
        }
        
        if(User.Role == "admin")
        {
            return RedirectToPage("/Admin");
        }

        IsAuthenticated = currentId != 0;
        IsOwner = currentId != 0 && currentId == viewId;

        // Избранное
        Favorites = (User.Favorites ?? new List<int>())
            .Select(fid => Manager.MaterialRepository.GetById(fid))
            .Where(m => m != null)
            .Select(m => m!)
            .ToList();

        // Материалы пользователя
        Authored = Manager.MaterialRepository.GetByAuthorId(User.Id);

        // Тесты для материалов и статистика
        MaterialTests = new Dictionary<int, List<Test>>();
        MaterialTestStats = new Dictionary<int, ResultStats>();

        foreach (var material in Authored)
        {
            var tests = Manager.TestRepository.GetByMaterialId(material.Id);
            MaterialTests[material.Id] = tests;

            var stats = new ResultStats();
            foreach (var test in tests)
            {
                var results = Manager.ResultTestRepository.GetByTestId(test.Id);
                stats.TotalAttempts += results.Count;
                stats.PassedCount += results.Count(r => r.Passed);
                if (results.Any())
                {
                    stats.AverageScore = results.Average(r => r.Score);
                }
            }
            MaterialTestStats[material.Id] = stats;
        }

        // Все тесты пользователя (для вкладки "Тесты")
        AllUserTests = Manager.TestRepository.GetByAuthorId(User.Id);

        // Общая статистика
        Stats = CalculateUserStats(currentId > 0 ? currentId : viewId);

        // Загрузка данных для старых графиков (если они нужны)
        LoadChartData(currentId > 0 ? currentId : viewId);

        // ---- ОТЧЁТНОСТЬ ----
        ReportPeriod = period;
        ReportType = reportType;
        if (period == "custom")
        {
            if (!string.IsNullOrEmpty(dateFrom) && DateTime.TryParse(dateFrom, out var df))
                ReportDateFrom = df;
            if (!string.IsNullOrEmpty(dateTo) && DateTime.TryParse(dateTo, out var dt))
                ReportDateTo = dt;
        }
        else
        {
            var now = DateTime.UtcNow;
            switch (period)
            {
                case "week": ReportDateFrom = now.AddDays(-7); break;
                case "month": ReportDateFrom = now.AddMonths(-1); break;
                case "year": ReportDateFrom = now.AddYears(-1); break;
            }
            ReportDateTo = now;
        }

        // Генерация данных для графиков отчётности
        ReportChartData = GenerateReportData(reportType);
        // ---------------------------------

        return Page();
    }

    private UserStats CalculateUserStats(int userId)
    {
        var stats = new UserStats();
        stats.TotalMaterials = Authored.Count;
        stats.TotalViews = Authored.Sum(m => m.Views);
        stats.TotalLikes = Authored.Sum(m => m.LikesBy?.Count ?? 0);

        var userTests = Manager.TestRepository.GetByAuthorId(userId);
        stats.TotalTests = userTests.Count;
        foreach (var test in userTests)
        {
            var results = Manager.ResultTestRepository.GetByTestId(test.Id);
            stats.TotalTestAttempts += results.Count;
            stats.TotalTestPassed += results.Count(r => r.Passed);
        }

        var comments = Manager.CommentRepository.GetByAuthorId(userId);
        stats.TotalComments = comments.Count;

        var activities = Manager.UserActivityRepository.GetByUserId(userId);
        stats.TotalActivities = activities.Count;

        return stats;
    }

    private void LoadChartData(int userId)
    {
        var activities = Manager.UserActivityRepository.GetByUserId(userId);
        var now = DateTime.UtcNow;
        var months = Enumerable.Range(0, 6).Select(i => now.AddMonths(-i).ToString("MMM yyyy")).Reverse().ToList();
        ActivityLabels = months;
        ActivityData = months.Select(m => activities.Count(a => a.CreatedAt.ToString("MMM yyyy") == m)).ToList();

        var userTests = Manager.TestRepository.GetByAuthorId(userId);
        TestTitles = userTests.Select(t => t.Title).ToList();
        TestScores = userTests.Select(t =>
        {
            var results = Manager.ResultTestRepository.GetByTestId(t.Id);
            return results.Any() ? results.Average(r => r.Score) : 0;
        }).ToList();

        var materials = Manager.MaterialRepository.GetByAuthorId(userId);
        MaterialTitles = materials.Select(m => m.Title.Length > 20 ? m.Title.Substring(0, 20) + "..." : m.Title).ToList();
        MaterialViews = materials.Select(m => m.Views).ToList();
    }

    // Генерация данных для отчётов (на основе реальных данных из репозиториев)
    private object GenerateReportData(string reportType)
    {
        var materials = Manager.MaterialRepository.GetAll();
        var tests = Manager.TestRepository.GetAll();
        var results = Manager.ResultTestRepository.GetAll();
        var activities = Manager.UserActivityRepository.GetAll();
        // UserRepository.GetAll() возвращает Response с сериализованным JSON в поле Message
        var usersResp = Manager.UserRepository.GetAll();
        var users = new List<User>();
        if (usersResp != null && usersResp.IsSuccess && !string.IsNullOrEmpty(usersResp.Message))
        {
            try
            {
                users = JsonSerializer.Deserialize<List<User>>(usersResp.Message) ?? new List<User>();
            }
            catch
            {
                users = new List<User>();
            }
        }

        // Фильтр по дате
        if (ReportDateFrom.HasValue && ReportDateTo.HasValue)
        {
            materials = materials.Where(m => m.CreatedAt >= ReportDateFrom && m.CreatedAt <= ReportDateTo).ToList();
            tests = tests.Where(t => t.CreatedAt >= ReportDateFrom && t.CreatedAt <= ReportDateTo).ToList();
            results = results.Where(r => r.CompletedAt >= ReportDateFrom && r.CompletedAt <= ReportDateTo).ToList();
            activities = activities.Where(a => a.CreatedAt >= ReportDateFrom && a.CreatedAt <= ReportDateTo).ToList();
        }

        switch (reportType)
        {
            case "categories":
                // Распределение по типам кузова (категории)
                var typeBodyGroups = materials.GroupBy(m => m.TypebodyId)
                                              .Select(g => new { Id = g.Key, Count = g.Count() })
                                              .ToList();
                var typeBodyNames = typeBodyGroups.Select(g => Manager.TypeBodyRepository.GetById(g.Id)?.Name ?? "Неизвестно").ToList();
                var typeBodyCounts = typeBodyGroups.Select(g => g.Count).ToList();
                return new
                {
                    categories = new
                    {
                        labels = typeBodyNames.Count == 0 ? new List<string> { "Нет данных" } : typeBodyNames,
                        values = typeBodyCounts.Count == 0 ? new List<int> { 0 } : typeBodyCounts
                    }
                };

            case "sections":
                // Разделы: статьи, тесты, комментарии
                var comments = Manager.CommentRepository?.GetAll() ?? new List<Comment>();
                return new
                {
                    sections = new
                    {
                        labels = new List<string> { "Статьи", "Тесты", "Комментарии" },
                        values = new List<int> { materials.Count, tests.Count, comments.Count }
                    }
                };

            case "timeline":
                // Динамика за последние 6 месяцев (месяц, статьи, тесты)
                var now = DateTime.UtcNow;
                var months = Enumerable.Range(0, 6).Select(i => now.AddMonths(-i).ToString("MMM yyyy")).Reverse().ToList();
                var articleCounts = months.Select(m =>
                {
                    var monthDate = DateTime.ParseExact(m, "MMM yyyy", System.Globalization.CultureInfo.InvariantCulture);
                    return materials.Count(a => a.CreatedAt.Month == monthDate.Month && a.CreatedAt.Year == monthDate.Year);
                }).ToList();
                var testCounts = months.Select(m =>
                {
                    var monthDate = DateTime.ParseExact(m, "MMM yyyy", System.Globalization.CultureInfo.InvariantCulture);
                    return tests.Count(t => t.CreatedAt.Month == monthDate.Month && t.CreatedAt.Year == monthDate.Year);
                }).ToList();
                return new
                {
                    timeline = new
                    {
                        labels = months.ToList(),
                        articles = articleCounts.ToList(),
                        news = testCounts.ToList()
                    }
                };

            case "activity":
                // Топ-5 активных пользователей по материалам, тестам, комментариям
                var userActivity = users.Select(u => new
                {
                    User = u,
                    Materials = materials.Count(m => m.AuthorId == u.Id),
                    Tests = tests.Count(t => t.AuthorId == u.Id),
                    Comments = Manager.CommentRepository?.GetByAuthorId(u.Id)?.Count ?? 0
                })
                .OrderByDescending(x => x.Materials + x.Tests + x.Comments)
                .Take(5)
                .ToList();

                return new
                {
                    activity = new
                    {
                        labels = userActivity.Select(x => x.User.Login).ToList(),
                        materials = userActivity.Select(x => x.Materials).ToList(),
                        tests = userActivity.Select(x => x.Tests).ToList(),
                        comments = userActivity.Select(x => x.Comments).ToList(),
                    }
                };

            case "publications":
                // Типы публикаций
                return new
                {
                    publications = new
                    {
                        labels = new List<string> { "Статьи", "Тесты", "Комментарии" },
                        values = new List<int> { materials.Count, tests.Count, Manager.CommentRepository?.GetAll().Count ?? 0 }
                    }
                };

            case "popularity":
                // Топ-5 популярных материалов по просмотрам и избранному
                var popularMaterials = materials.OrderByDescending(m => m.Views + (m.LikesBy?.Count ?? 0))
                                                .Take(5)
                                                .ToList();
                return new
                {
                    popularity = new
                    {
                        labels = popularMaterials.Select(m => m.Title.Length > 20 ? m.Title.Substring(0, 20) + "..." : m.Title).ToList(),
                        views = popularMaterials.Select(m => m.Views).ToList(), // views list
                        favorites = popularMaterials.Select(m => m.LikesBy?.Count ?? 0).ToList()
                    }
                };

            default:
                return new { };
        }
    }

    // ----- ОБРАБОТЧИКИ (остаются без изменений) -----
    public IActionResult OnPostLogout()
    {
        Response.Cookies.Delete("jwt");
        return RedirectToPage("/Index");
    }

    public IActionResult OnPostAddMaterial(AddMaterialRequest request)
    {
        var token = Request.Cookies["jwt"];
        var currentId = Manager.JwtService.GetUserId(token) ?? 0;
        if (currentId == 0)
        {
            PopupMessage = "Нужно войти в систему";
            return RedirectToPage();
        }

        if (string.IsNullOrWhiteSpace(request.Title))
        {
            PopupMessage = "Название материала не может быть пустым";
            return RedirectToPage();
        }

        var material = new Material
        {
            Title = request.Title.Trim(),
            Content = request.Content?.Trim() ?? "",
            AuthorId = currentId,
            Manufacturer = request.Manufacturer,
            Year = request.Year,
            ImageUrls = request.ImageUrls?.Split(',', StringSplitOptions.RemoveEmptyEntries)
                                      .Select(u => u.Trim())
                                      .ToList() ?? new List<string>(),
            VideoUrls = new List<string>(),
            CategoryIds = new List<int>(),
            TypeId = 1,
            TypebodyId = request.TypeBodyId ?? 1,
            Status = MaterialStatus.Pending,
            Views = 0,
            LikesBy = new List<int>(),
            DisLikesBy = new List<int>(),
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            TechnicalSpecs = new TechnicalSpecs()
        };

        Manager.MaterialRepository.Add(material);

        var added = Manager.MaterialRepository.GetById(material.Id);
        if (added != null)
        {
            PopupMessage = "Материал успешно добавлен и отправлен на модерацию";
            Manager.UserActivityRepository.Add(new UserActivity
            {
                UserId = currentId,
                Action = "ArticleAdded",
                MaterialId = added.Id,
                CreatedAt = DateTime.UtcNow
            });
        }
        else
        {
            PopupMessage = "Ошибка при добавлении материала";
        }

        return RedirectToPage();
    }

    public IActionResult OnPostUpdateMaterial(UpdateMaterialRequest request)
    {
        var token = Request.Cookies["jwt"];
        var currentId = Manager.JwtService.GetUserId(token) ?? 0;
        if (currentId == 0)
        {
            PopupMessage = "Нужно войти в систему";
            return RedirectToPage();
        }

        var material = Manager.MaterialRepository.GetById(request.MaterialId);
        if (material == null || material.AuthorId != currentId)
        {
            PopupMessage = "Материал не найден или нет прав";
            return RedirectToPage();
        }

        if (!string.IsNullOrWhiteSpace(request.Title)) material.Title = request.Title.Trim();
        if (!string.IsNullOrWhiteSpace(request.Content)) material.Content = request.Content.Trim();
        if (!string.IsNullOrWhiteSpace(request.Manufacturer)) material.Manufacturer = request.Manufacturer;
        if (request.Year.HasValue) material.Year = request.Year;

        material.UpdatedAt = DateTime.UtcNow;
        Manager.MaterialRepository.Update(material);
        PopupMessage = "Материал обновлен";

        return RedirectToPage();
    }

    public IActionResult OnPostUpdateMaterialFull(UpdateMaterialFullRequest request)
    {
        var token = Request.Cookies["jwt"];
        var currentId = Manager.JwtService.GetUserId(token) ?? 0;
        if (currentId == 0)
        {
            PopupMessage = "Нужно войти в систему";
            return RedirectToPage();
        }

        var material = Manager.MaterialRepository.GetById(request.MaterialId);
        if (material == null || material.AuthorId != currentId)
        {
            PopupMessage = "Материал не найден или нет прав";
            return RedirectToPage();
        }

        if (!string.IsNullOrWhiteSpace(request.Title)) material.Title = request.Title.Trim();
        if (!string.IsNullOrWhiteSpace(request.Content)) material.Content = request.Content.Trim();
        if (!string.IsNullOrWhiteSpace(request.Manufacturer)) material.Manufacturer = request.Manufacturer;
        if (request.Year.HasValue) material.Year = request.Year;
        if (request.TypeBodyId.HasValue) material.TypebodyId = request.TypeBodyId.Value;
        if (!string.IsNullOrWhiteSpace(request.ImageUrls))
            material.ImageUrls = request.ImageUrls.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(u => u.Trim()).ToList();
        if (!string.IsNullOrWhiteSpace(request.VideoUrls))
            material.VideoUrls = request.VideoUrls.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(u => u.Trim()).ToList();
        if (!string.IsNullOrWhiteSpace(request.CategoryIds))
            material.CategoryIds = request.CategoryIds.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(int.Parse).ToList();

        if (material.TechnicalSpecs == null) material.TechnicalSpecs = new TechnicalSpecs();
        if (!string.IsNullOrWhiteSpace(request.TechEngine)) material.TechnicalSpecs.Engine = request.TechEngine;
        if (!string.IsNullOrWhiteSpace(request.TechPower)) material.TechnicalSpecs.Power = request.TechPower;
        if (!string.IsNullOrWhiteSpace(request.TechTopSpeed)) material.TechnicalSpecs.TopSpeed = request.TechTopSpeed;
        if (!string.IsNullOrWhiteSpace(request.TechWeight)) material.TechnicalSpecs.Weight = request.TechWeight;

        material.UpdatedAt = DateTime.UtcNow;
        Manager.MaterialRepository.Update(material);
        PopupMessage = "Материал обновлён";
        return RedirectToPage();
    }

    public IActionResult OnPostDeleteMaterial(int materialId)
    {
        var token = Request.Cookies["jwt"];
        var currentId = Manager.JwtService.GetUserId(token) ?? 0;
        if (currentId == 0)
        {
            PopupMessage = "Нужно войти в систему";
            return RedirectToPage();
        }

        var material = Manager.MaterialRepository.GetById(materialId);
        if (material == null || material.AuthorId != currentId)
        {
            PopupMessage = "Материал не найден или нет прав";
            return RedirectToPage();
        }

        var tests = Manager.TestRepository.GetByMaterialId(materialId);
        foreach (var test in tests)
        {
            var results = Manager.ResultTestRepository.GetByTestId(test.Id);
            foreach (var result in results)
            {
                Manager.ResultTestRepository.Delete(result.Id);
            }
            Manager.TestRepository.Delete(test.Id);
        }

        var comments = Manager.CommentRepository.GetByMaterialId(materialId);
        foreach (var comment in comments)
        {
            Manager.CommentRepository.Delete(comment.Id);
        }

        Manager.MaterialRepository.Delete(materialId);
        PopupMessage = "Материал удален";

        return RedirectToPage();
    }

    public IActionResult OnPostRemoveFromFavorites(int materialId)
    {
        var token = Request.Cookies["jwt"];
        var currentId = Manager.JwtService.GetUserId(token) ?? 0;
        if (currentId == 0)
        {
            PopupMessage = "Нужно войти в систему";
            return RedirectToPage();
        }

        var user = Manager.UserRepository.GetById(currentId);
        if (user != null && user.Favorites != null && user.Favorites.Contains(materialId))
        {
            user.Favorites.Remove(materialId);
            Manager.UserRepository.Update(user);
            PopupMessage = "Материал удален из избранного";
        }

        return RedirectToPage();
    }
}

// DTO классы (оставлены без изменений)
public class AddMaterialRequest
{
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public string? Manufacturer { get; set; }
    public int? Year { get; set; }
    public int? TypeBodyId { get; set; }
    public string? ImageUrls { get; set; }
}

public class UpdateMaterialRequest
{
    public int MaterialId { get; set; }
    public string? Title { get; set; }
    public string? Content { get; set; }
    public string? Manufacturer { get; set; }
    public int? Year { get; set; }
}

public class UpdateMaterialFullRequest
{
    public int MaterialId { get; set; }
    public string? Title { get; set; }
    public string? Content { get; set; }
    public string? Manufacturer { get; set; }
    public int? Year { get; set; }
    public int? TypeBodyId { get; set; }
    public string? ImageUrls { get; set; }
    public string? VideoUrls { get; set; }
    public string? TechEngine { get; set; }
    public string? TechPower { get; set; }
    public string? TechTopSpeed { get; set; }
    public string? TechWeight { get; set; }
    public string? CategoryIds { get; set; }
}

public class ResultStats
{
    public int TotalAttempts { get; set; }
    public int PassedCount { get; set; }
    public double AverageScore { get; set; }
    public double PassRate => TotalAttempts > 0 ? (double)PassedCount / TotalAttempts * 100 : 0;
}

public class UserStats
{
    public int TotalMaterials { get; set; }
    public int TotalViews { get; set; }
    public int TotalLikes { get; set; }
    public int TotalTests { get; set; }
    public int TotalTestAttempts { get; set; }
    public int TotalTestPassed { get; set; }
    public int TotalComments { get; set; }
    public int TotalActivities { get; set; }

    public double TestPassRate => TotalTestAttempts > 0 ? (double)TotalTestPassed / TotalTestAttempts * 100 : 0;
}