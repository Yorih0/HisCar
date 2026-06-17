using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Text.Json;

namespace HisCar.Pages;

public class AdminModel : PageModel
{
    public List<Material> Materials { get; set; } = new();
    public List<Test> Tests { get; set; } = new();
    public List<Comment> Comments { get; set; } = new();
    public List<Feedback> Feedbacks { get; set; } = new();

    // Новые свойства для отчётности
    public string ReportPeriod { get; set; } = "week";
    public string ReportType { get; set; } = "categories";
    public DateTime? ReportDateFrom { get; set; }
    public DateTime? ReportDateTo { get; set; }
    public object ReportChartData { get; set; } = new { };

    [TempData]
    public string? PopupMessage { get; set; }

    public IActionResult OnGet(string period = "week", string reportType = "categories", string dateFrom = null, string dateTo = null)
    {
        var token = Request.Cookies["jwt"];
        var currentId = Manager.JwtService.GetUserId(token) ?? 0;
        if (currentId == 0)
        {
            PopupMessage = "Нужно войти в систему";
            return RedirectToPage("/Index");
        }

        var user = Manager.UserRepository.GetById(currentId);
        if (user == null || user.Role != "admin")
        {
            PopupMessage = "Нет прав доступа";
            return RedirectToPage("/Index");
        }

        Materials = Manager.MaterialRepository.GetPending();
        Tests = Manager.TestRepository.GetPending();
        Comments = Manager.CommentRepository.GetPendingComments();

        // --- Отчётность ---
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

        ReportChartData = GenerateAdminReport(ReportDateFrom, ReportDateTo);
        // load feedbacks
        Feedbacks = Manager.FeedbackRepository.GetAll().OrderByDescending(f => f.CreatedAt).ToList();
        // -------------------------

        return Page();
    }

    public IActionResult OnPostLogout()
    {
        Response.Cookies.Delete("jwt");
        return RedirectToPage("/Index");
    }

    public IActionResult OnPostVerifyMaterial(int materialId)
    {
        Manager.MaterialRepository.Verify(materialId);
        PopupMessage = "Материал подтверждён";
        return RedirectToPage();
    }

    public IActionResult OnPostRejectMaterial(int materialId)
    {
        Manager.MaterialRepository.Reject(materialId);
        PopupMessage = "Материал отклонён";
        return RedirectToPage();
    }

    public IActionResult OnPostVerifyTest(int testId)
    {
        Manager.TestRepository.Verify(testId);
        PopupMessage = "Тест подтверждён";
        return RedirectToPage();
    }

    public IActionResult OnPostRejectTest(int testId)
    {
        Manager.TestRepository.Reject(testId);
        PopupMessage = "Тест отклонён";
        return RedirectToPage();
    }

    public IActionResult OnPostApproveComment(int commentId)
    {
        Manager.CommentRepository.Approve(commentId);
        PopupMessage = "Комментарий подтверждён";
        return RedirectToPage();
    }

    public IActionResult OnPostRejectComment(int commentId)
    {
        Manager.CommentRepository.Reject(commentId);
        PopupMessage = "Комментарий отклонён";
        return RedirectToPage();
    }

    public IActionResult OnPostUpdateFeedbackStatus(int id, string status)
    {
        var token = Request.Cookies["jwt"];
        var currentId = Manager.JwtService.GetUserId(token) ?? 0;
        if (currentId == 0) return RedirectToPage("/Index");
        var user = Manager.UserRepository.GetById(currentId);
        if (user == null || user.Role != "admin") return RedirectToPage("/Index");

        Manager.FeedbackRepository.UpdateStatus(id, status);
        PopupMessage = "Статус изменён";
        return RedirectToPage();
    }

    public IActionResult OnPostDeleteFeedback(int id)
    {
        var token = Request.Cookies["jwt"];
        var currentId = Manager.JwtService.GetUserId(token) ?? 0;
        if (currentId == 0) return RedirectToPage("/Index");
        var user = Manager.UserRepository.GetById(currentId);
        if (user == null || user.Role != "admin") return RedirectToPage("/Index");

        Manager.FeedbackRepository.Delete(id);
        PopupMessage = "Обращение удалено";
        return RedirectToPage();
    }

    public IActionResult OnGetReportData(string period, string reportType, string dateFrom, string dateTo)
    {
        // Аналогично OnGet, но возвращаем только данные для графиков
        // Устанавливаем ReportPeriod, ReportType, ReportDateFrom, ReportDateTo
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

        var data = GenerateAdminReport(ReportDateFrom, ReportDateTo);
        return new JsonResult(data);
    }

    private object GenerateAdminReport(DateTime? from, DateTime? to)
    {
        var materials = Manager.MaterialRepository.GetAll();
        var tests = Manager.TestRepository.GetAll();
        var results = Manager.ResultTestRepository.GetAll();
        var activities = Manager.UserActivityRepository.GetAll();

        // Фильтрация по дате
        if (from.HasValue && to.HasValue)
        {
            materials = materials.Where(m => m.CreatedAt >= from && m.CreatedAt <= to).ToList();
            tests = tests.Where(t => t.CreatedAt >= from && t.CreatedAt <= to).ToList();
            results = results.Where(r => r.CompletedAt >= from && r.CompletedAt <= to).ToList();
            activities = activities.Where(a => a.CreatedAt >= from && a.CreatedAt <= to).ToList();
        }

        // --- Категории (по типам кузова) ---
        var typeGroups = materials
            .GroupBy(m => m.TypebodyId)
            .Select(g => new { Id = g.Key, Count = g.Count() })
            .ToList();
        var typeNames = typeGroups
            .Select(g => Manager.TypeBodyRepository.GetById(g.Id)?.Name ?? "Неизвестно")
            .ToList();
        var typeCounts = typeGroups.Select(g => g.Count).ToList();

        // --- Разделы ---
        var sectionsLabels = new List<string> { "Статьи", "Тесты", "Комментарии" };
        var sectionsValues = new List<int>
        {
            materials.Count,
            tests.Count,
            Manager.CommentRepository.GetAll().Count
        };

        // --- Динамика за 6 месяцев (русская локаль) ---
        var ruCulture = new System.Globalization.CultureInfo("ru-RU");
        var now = DateTime.UtcNow;
        var months = Enumerable.Range(0, 6)
            .Select(i => now.AddMonths(-i).ToString("MMM yyyy", ruCulture))
            .Reverse()
            .ToList();

        var articleCounts = months.Select(m =>
        {
            var md = DateTime.ParseExact(m, "MMM yyyy", ruCulture);
            return materials.Count(a => a.CreatedAt.Month == md.Month && a.CreatedAt.Year == md.Year);
        }).ToList();

        var testCounts = months.Select(m =>
        {
            var md = DateTime.ParseExact(m, "MMM yyyy", ruCulture);
            return tests.Count(t => t.CreatedAt.Month == md.Month && t.CreatedAt.Year == md.Year);
        }).ToList();

        // --- Активность пользователей (топ-5) ---
        // Получаем список пользователей через репозиторий (предположим, что GetAll возвращает List<User>)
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
        var userActivity = users
            .Select(u => new
            {
                Login = u.Login,
                Materials = materials.Count(m => m.AuthorId == u.Id),
                Tests = tests.Count(t => t.AuthorId == u.Id),
                Comments = Manager.CommentRepository.GetByAuthorId(u.Id).Count
            })
            .OrderByDescending(x => x.Materials + x.Tests + x.Comments)
            .Take(5)
            .ToList();

        // --- Популярность материалов (топ-5) ---
        var popular = materials
            .OrderByDescending(m => m.Views + (m.LikesBy?.Count ?? 0))
            .Take(5)
            .ToList();

        // --- Результаты тестов (для дополнительного графика, если нужно) ---
        var testResultLabels = results
            .Select(r => r.TestId)
            .Distinct()
            .Select(id => Manager.TestRepository.GetById(id)?.Title ?? id.ToString())
            .ToList();
        var avgScores = results
            .GroupBy(r => r.TestId)
            .Select(g => g.Average(x => x.Score))
            .ToList();

        return new
        {
            categories = new { labels = typeNames, values = typeCounts },
            sections = new { labels = sectionsLabels, values = sectionsValues },
            timeline = new { labels = months, articles = articleCounts, news = testCounts },
            activity = new
            {
                labels = userActivity.Select(u => u.Login).ToList(),
                materials = userActivity.Select(u => u.Materials).ToList(),
                tests = userActivity.Select(u => u.Tests).ToList(),
                comments = userActivity.Select(u => u.Comments).ToList()
            },
            publications = new
            {
                labels = new List<string> { "Статьи", "Тесты", "Комментарии" },
                values = new List<int> { materials.Count, tests.Count, Manager.CommentRepository.GetAll().Count }
            },
            popularity = new
            {
                labels = popular.Select(m => m.Title.Length > 20 ? m.Title.Substring(0, 20) + "..." : m.Title).ToList(),
                views = popular.Select(m => m.Views).ToList(),
                favorites = popular.Select(m => m.LikesBy?.Count ?? 0).ToList()
            },
            testResults = new
            {
                labels = testResultLabels,
                avgScores = avgScores
            }
        };
    }
}
