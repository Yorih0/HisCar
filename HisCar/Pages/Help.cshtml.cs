using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace HisCar.Pages;

public class HelpModel : PageModel
{
    public class InputModel
    {
        [Required]
        public string Type { get; set; } = "suggestion";

        [Required]
        [StringLength(2000, MinimumLength = 5)]
        public string Content { get; set; } = string.Empty;
    }

    [BindProperty]
    public InputModel Input { get; set; } = new InputModel();

    public string? ResultMessage { get; set; }

    public void OnGet()
    {
    }

    public IActionResult OnPost()
    {
        if (!ModelState.IsValid)
        {
            ResultMessage = null;
            return Page();
        }

        try
        {
            var token = Request.Cookies["jwt"];
            var userId = Manager.JwtService.GetUserId(token) ?? 0;

            var fb = new Feedback
            {
                UserId = userId,
                Type = Input.Type,
                Content = Input.Content,
                Status = "pending"
            };

            Manager.FeedbackRepository.Add(fb);
            ResultMessage = "Спасибо! Ваше сообщение получено.";
            ModelState.Clear();
            Input = new InputModel();
        }
        catch
        {
            ResultMessage = "Не удалось отправить сообщение. Попробуйте позже.";
        }

        return Page();
    }
}
