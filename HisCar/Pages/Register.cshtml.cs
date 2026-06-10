using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Http;

namespace HisCar.Pages
{
    public class RegisterModel : PageModel
    {
        [BindProperty]
        public string Login { get; set; } = string.Empty;

        [BindProperty]
        public string Email { get; set; } = string.Empty;

        [BindProperty]
        public string Password { get; set; } = string.Empty;

        [BindProperty]
        public string ConfirmPassword { get; set; } = string.Empty;

        [TempData]
        public string? PopupMessage { get; set; }

        public IActionResult OnGet()
        {
            string? token = Request.Cookies["jwt"];

            if (string.IsNullOrEmpty(token))
                return Page();

            var principal = Manager.JwtService.ValidateToken(token);

            if (principal != null)
                return RedirectToPage("/Index");

            Response.Cookies.Delete("jwt");

            return Page();
        }

        public IActionResult OnPost()
        {
            try
            {
                if (Password != ConfirmPassword)
                {
                    PopupMessage = "Пароли не совпадают";
                    return RedirectToPage();
                }

                var response = Manager.UserRepository.ValidateLogin(Login);
                if (!response.IsSuccess)
                {
                    PopupMessage = response.Message;
                    return RedirectToPage();
                }
                response = Manager.UserRepository.ValidateUniqueLogin(Login);
                if (!response.IsSuccess)
                {
                    PopupMessage = response.Message;
                    return RedirectToPage();
                }
                response = Manager.UserRepository.ValidateEmail(Email);
                if (!response.IsSuccess)
                {
                    PopupMessage = response.Message;
                    return RedirectToPage();
                }
                response = Manager.UserRepository.ValidateUniqueEmail(Email);
                if (!response.IsSuccess)
                {
                    PopupMessage = response.Message;
                    return RedirectToPage();
                }
                response = Manager.UserRepository.ValidatePassword(Password);
                if (!response.IsSuccess)
                {
                    PopupMessage = response.Message;
                    return RedirectToPage();
                }
                

                var mailResponse = Manager.MailService.SendCode(Email.Trim());

                if (!mailResponse.IsSuccess)
                {
                    PopupMessage = mailResponse.Message ?? "Ошибка при отправке письма";
                    return RedirectToPage();
                }
                Response.Cookies.Append("action", "reg");
                Response.Cookies.Append("login", Login);
                Response.Cookies.Append("email", Email);
                Response.Cookies.Append("password", Password);

                return RedirectToPage("/ConfirmEmail");
            }
            catch (Exception ex)
            {
                PopupMessage = ex.Message;
                return RedirectToPage();
            }
        }
    }
}
