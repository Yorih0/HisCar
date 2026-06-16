using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace HisCar.Pages;

public class TakeTestModel : PageModel
{
    public Test? Test { get; set; }
    public bool IsReadOnly { get; set; } = false;

    [TempData]
    public string? PopupMessage { get; set; }

    public IActionResult OnGet(int id)
    {
        var token = Request.Cookies["jwt"];
        var currentId = Manager.JwtService.GetUserId(token) ?? 0;
        if (currentId == 0)
        {
            PopupMessage = "Нужно войти в систему";
            return RedirectToPage("/Index");
        }

        var test = Manager.TestRepository.GetById(id);
        if (test == null)
        {
            PopupMessage = "Тест не найден";
            return Page();
        }

        if (test.Status != "verified")
        {
            IsReadOnly = true;
        }

        // Fallback для пустых Options
        foreach (var q in test.Questions)
        {
            if (q.Options == null || q.Options.Count == 0)
            {
                if (q.Type == "single" || q.Type == "single_choice")
                {
                    q.Options = new List<TestOption>
                    {
                        new TestOption { Id = 1, Text = "Вариант A", IsCorrect = false },
                        new TestOption { Id = 2, Text = "Вариант B", IsCorrect = true }
                    };
                }
                else if (q.Type == "multiple" || q.Type == "multiple_choice")
                {
                    q.Options = new List<TestOption>
                    {
                        new TestOption { Id = 1, Text = "Вариант 1", IsCorrect = true },
                        new TestOption { Id = 2, Text = "Вариант 2", IsCorrect = false },
                        new TestOption { Id = 3, Text = "Вариант 3", IsCorrect = true }
                    };
                }
                // Для open_answer варианты не нужны
            }
        }

        Test = test;
        return Page();
    }

    public IActionResult OnPostSubmit(int testId)
    {
        var token = Request.Cookies["jwt"];
        var currentId = Manager.JwtService.GetUserId(token) ?? 0;
        if (currentId == 0)
        {
            PopupMessage = "Нужно войти в систему";
            return RedirectToPage("/Index");
        }

        var test = Manager.TestRepository.GetById(testId);
        if (test == null)
        {
            PopupMessage = "Тест не найден";
            return RedirectToPage("/Index");
        }

        if (test.Status != "verified")
        {
            PopupMessage = "Этот тест ещё не доступен для прохождения.";
            return RedirectToPage(new { id = testId });
        }

        var answers = new List<TestAnswer>();
        int totalPoints = test.Questions.Sum(q => q.Points);
        int pointsEarned = 0;

        foreach (var q in test.Questions)
        {
            var isSingle = (q.Type == "single" || q.Type == "single_choice");
            var isMultiple = (q.Type == "multiple" || q.Type == "multiple_choice");
            var isOpen = (q.Type == "open_answer" || q.Type == "open");

            if (isOpen)
            {
                var userText = Request.Form[$"q_{q.Id}"];
                var isCorrect = !string.IsNullOrWhiteSpace(userText);
                answers.Add(new TestAnswer { QuestionId = q.Id, SelectedOptions = new List<int>(), IsCorrect = isCorrect });
                if (isCorrect) pointsEarned += q.Points;
            }
            else if (isSingle)
            {
                var val = Request.Form[$"q_{q.Id}"];
                if (!string.IsNullOrEmpty(val) && int.TryParse(val, out var selected))
                {
                    var opt = q.Options.FirstOrDefault(o => o.Id == selected);
                    bool correct = opt != null && opt.IsCorrect == true;
                    answers.Add(new TestAnswer { QuestionId = q.Id, SelectedOptions = new List<int> { selected }, IsCorrect = correct });
                    if (correct) pointsEarned += q.Points;
                }
                else
                {
                    answers.Add(new TestAnswer { QuestionId = q.Id, SelectedOptions = new List<int>(), IsCorrect = false });
                }
            }
            else if (isMultiple)
            {
                var vals = Request.Form[$"q_{q.Id}"];
                var selectedOptions = new List<int>();
                if (!string.IsNullOrEmpty(vals))
                {
                    foreach (var v in vals)
                    {
                        if (int.TryParse(v, out var sid)) selectedOptions.Add(sid);
                    }
                }

                var correctOptionIds = q.Options.Where(o => o.IsCorrect == true).Select(o => o.Id).OrderBy(x => x).ToList();
                var selSorted = selectedOptions.OrderBy(x => x).ToList();
                bool correctAll = correctOptionIds.SequenceEqual(selSorted);
                answers.Add(new TestAnswer { QuestionId = q.Id, SelectedOptions = selectedOptions, IsCorrect = correctAll });
                if (correctAll) pointsEarned += q.Points;
            }
        }

        int scorePercent = totalPoints == 0 ? 0 : (int)Math.Round((double)pointsEarned / totalPoints * 100);

        var result = new ResultTest
        {
            UserId = currentId,
            TestId = testId,
            Score = scorePercent,
            PointsEarned = pointsEarned,
            TotalPoints = totalPoints,
            Answers = answers,
            Passed = scorePercent >= test.PassingScore
        };

        Manager.ResultTestRepository.Add(result);

        PopupMessage = $"Вы набрали {pointsEarned}/{totalPoints} баллов ({scorePercent}%). " +
                        (result.Passed ? "Поздравляем, тест пройден!" : "К сожалению, тест не пройден.");

        return RedirectToPage(new { id = testId });
    }
}