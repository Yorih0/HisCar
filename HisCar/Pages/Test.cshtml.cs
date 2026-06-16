using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace HisCar.Pages;

public class TestsModel : PageModel
{
    public int? MaterialId { get; set; }
    public Material? Material { get; set; }
    public List<Test> Tests { get; set; } = new();
    public Dictionary<int, ResultStats> TestResults { get; set; } = new();
    public bool IsOwner { get; set; }

    [TempData]
    public string? PopupMessage { get; set; }

    public IActionResult OnGet(int? materialId)
    {
        var token = Request.Cookies["jwt"];
        var currentId = Manager.JwtService.GetUserId(token) ?? 0;
        if (currentId == 0)
        {
            PopupMessage = "Нужно войти в систему";
            return RedirectToPage("/Index");
        }

        MaterialId = materialId;
        if (materialId.HasValue)
        {
            Material = Manager.MaterialRepository.GetById(materialId.Value);
            if (Material == null || Material.AuthorId != currentId)
            {
                PopupMessage = "Статья не найдена или у вас нет прав";
                return RedirectToPage("/Profile");
            }
            Tests = Manager.TestRepository.GetByMaterialId(materialId.Value);
        }
        else
        {
            Tests = Manager.TestRepository.GetByAuthorId(currentId);
        }

        IsOwner = true;

        foreach (var test in Tests)
        {
            var results = Manager.ResultTestRepository.GetByTestId(test.Id);
            var stats = new ResultStats
            {
                TotalAttempts = results.Count,
                PassedCount = results.Count(r => r.Passed),
                AverageScore = results.Any() ? results.Average(r => r.Score) : 0
            };
            TestResults[test.Id] = stats;
        }

        return Page();
    }

    public IActionResult OnPostCreate(int materialId, string Title, string? Description, int PassingScore)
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
            PopupMessage = "Статья не найдена или нет прав";
            return RedirectToPage();
        }

        if (string.IsNullOrWhiteSpace(Title))
        {
            PopupMessage = "Название теста обязательно";
            return RedirectToPage(new { materialId });
        }

        var test = new Test
        {
            Title = Title.Trim(),
            Description = Description?.Trim() ?? "",
            AuthorId = currentId,
            MaterialId = materialId,
            PassingScore = PassingScore,
            Status = "pending",
            Questions = new List<TestQuestion>(),
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        Manager.TestRepository.Add(test);
        PopupMessage = "Тест создан и отправлен на модерацию";
        Manager.UserActivityRepository.Add(new UserActivity
        {
            UserId = currentId,
            Action = "TestAdded",
            MaterialId = materialId,
            CreatedAt = DateTime.UtcNow
        });

        return RedirectToPage(new { materialId });
    }

    public IActionResult OnPostUpdate(UpdateTestFullRequest request)
    {
        var token = Request.Cookies["jwt"];
        var currentId = Manager.JwtService.GetUserId(token) ?? 0;
        if (currentId == 0)
        {
            PopupMessage = "Нужно войти в систему";
            return RedirectToPage();
        }

        var test = Manager.TestRepository.GetById(request.TestId);
        if (test == null || test.AuthorId != currentId)
        {
            PopupMessage = "Тест не найден или нет прав";
            return RedirectToPage();
        }

        test.Title = request.Title?.Trim() ?? test.Title;
        test.Description = request.Description?.Trim() ?? test.Description;
        test.PassingScore = request.PassingScore;
        test.Questions = request.Questions.Select(q => new TestQuestion
        {
            Text = q.Text,
            Type = q.Type,
            Points = q.Points,
            Explanation = q.Explanation,
            Options = q.Options.Select(o => new TestOption
            {
                Text = o.Text,
                IsCorrect = o.IsCorrect
            }).ToList()
        }).ToList();
        test.UpdatedAt = DateTime.UtcNow;
        Manager.TestRepository.Update(test);
        PopupMessage = "Тест обновлён";
        return RedirectToPage(new { materialId = test.MaterialId });
    }

    public IActionResult OnPostDelete(int testId)
    {
        var token = Request.Cookies["jwt"];
        var currentId = Manager.JwtService.GetUserId(token) ?? 0;
        if (currentId == 0)
        {
            PopupMessage = "Нужно войти в систему";
            return RedirectToPage();
        }

        var test = Manager.TestRepository.GetById(testId);
        if (test == null || test.AuthorId != currentId)
        {
            PopupMessage = "Тест не найден или нет прав";
            return RedirectToPage();
        }

        var results = Manager.ResultTestRepository.GetByTestId(testId);
        foreach (var result in results)
            Manager.ResultTestRepository.Delete(result.Id);

        var materialId = test.MaterialId;
        Manager.TestRepository.Delete(testId);
        PopupMessage = "Тест удалён";
        return RedirectToPage(new { materialId });
    }
}

public class UpdateTestFullRequest
{
    public int TestId { get; set; }
    public string? Title { get; set; }
    public string? Description { get; set; }
    public int PassingScore { get; set; }
    public List<TestQuestionDto> Questions { get; set; } = new();
}

public class TestQuestionDto
{
    public string Text { get; set; } = string.Empty;
    public string Type { get; set; } = "single_choice";
    public int Points { get; set; } = 1;
    public string? Explanation { get; set; }
    public List<TestOptionDto> Options { get; set; } = new();
}

public class TestOptionDto
{
    public string Text { get; set; } = string.Empty;
    public bool IsCorrect { get; set; }
}