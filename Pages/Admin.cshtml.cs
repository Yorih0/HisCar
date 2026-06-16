using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace HisCar.Pages;

public class AdminModel : PageModel
{
    public List<Material> Materials { get; set; } = new();
    public List<Test> Tests { get; set; } = new();
    public List<Comment> Comments { get; set; } = new();
    public object ReportChartData { get; set; } = new { };

    [TempData]
    public string? PopupMessage { get; set; }

    public IActionResult OnGet()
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
        Comments = Manager.CommentRepository.GetPending();

        ReportChartData = GenerateAdminReport();

        return Page();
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

    private object GenerateAdminReport()
    {
        var materials = Manager.MaterialRepository.GetAll();
        var tests = Manager.TestRepository.GetAll();
        var results = Manager.ResultTestRepository.GetAll();
        var activities = Manager.UserActivityRepository.GetAll();

        // категории
        var typeGroups = materials.GroupBy(m => m.CategoryIds?.FirstOrDefault() ?? 0)
                                 .Select(g => new { Id = g.Key, Count = g.Count() })
                                 .ToList();
        var typeNames = typeGroups.Select(g => Manager.CategoryRepository.GetById(g.Id)?.Name ?? "Неизвестно").ToList();
        var typeCounts = typeGroups.Select(g => g.Count).ToList();

        // разделы
        var sectionsLabels = new List<string> { "Статьи", "Тесты", "Комментарии" };
        var sectionsValues = new List<int> { materials.Count, tests.Count, Manager.CommentRepository.GetAll().Count };

        // timeline за 6 месяцев
        var now = DateTime.UtcNow;
        var months = Enumerable.Range(0, 6).Select(i => now.AddMonths(-i).ToString("MMM yyyy")).Reverse().ToList();
        var articleCounts = months.Select(m =>
        {
            var md = DateTime.ParseExact(m, "MMM yyyy", System.Globalization.CultureInfo.InvariantCulture);
            return materials.Count(a => a.CreatedAt.Month == md.Month && a.CreatedAt.Year == md.Year);
        }).ToList();
        var newsCounts = months.Select(m => tests.Count(t => t.CreatedAt.Month == DateTime.ParseExact(m, "MMM yyyy", System.Globalization.CultureInfo.InvariantCulture).Month && t.CreatedAt.Year == DateTime.ParseExact(m, "MMM yyyy", System.Globalization.CultureInfo.InvariantCulture).Year)).ToList();

        // активность пользователей
        var userActivity = Manager.UserRepository.GetAll();
        List<User> usersList = new();
        if (userActivity != null && userActivity.IsSuccess && !string.IsNullOrEmpty(userActivity.Message))
        {
            try { usersList = System.Text.Json.JsonSerializer.Deserialize<List<User>>(userActivity.Message) ?? new List<User>(); } catch { usersList = new List<User>(); }
        }
        var topUsers = usersList.Select(u => new
        {
            Login = u.Login,
            Materials = materials.Count(m => m.AuthorId == u.Id),
            Tests = tests.Count(t => t.AuthorId == u.Id),
            Comments = Manager.CommentRepository.GetByAuthorId(u.Id).Count
        }).OrderByDescending(x => x.Materials + x.Tests + x.Comments).Take(10).ToList();

        // популярность
        var popular = materials.OrderByDescending(m => m.Views + (m.LikesBy?.Count ?? 0)).Take(10).ToList();

        return new
        {
            categories = new { labels = typeNames, values = typeCounts },
            sections = new { labels = sectionsLabels, values = sectionsValues },
            timeline = new { labels = months, articles = articleCounts, news = newsCounts },
            activity = new { labels = topUsers.Select(u => u.Login).ToList(), materials = topUsers.Select(u => u.Materials).ToList(), tests = topUsers.Select(u => u.Tests).ToList(), comments = topUsers.Select(u => u.Comments).ToList() },
            publications = new { labels = new List<string> { "Статьи", "Тесты", "Комментарии" }, values = new List<int> { materials.Count, tests.Count, Manager.CommentRepository.GetAll().Count } },
            popularity = new { labels = popular.Select(m => m.Title).ToList(), views = popular.Select(m => m.Views).ToList(), favorites = popular.Select(m => m.LikesBy?.Count ?? 0).ToList() },
            testResults = new { labels = results.Select(r => r.TestId).Distinct().Select(id => Manager.TestRepository.GetById(id)?.Title ?? id.ToString()).ToList(), avgScores = results.GroupBy(r => r.TestId).Select(g => g.Average(x => x.Score)).ToList() }
        };
    }
}
