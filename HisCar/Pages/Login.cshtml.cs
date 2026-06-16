using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Http;
using System;
using System.Text.Json;

namespace HisCar.Pages
{
    public class LoginModel : PageModel
    {
        [BindProperty]
        public string Login { get; set; } = string.Empty;

        [BindProperty]
        public string Password { get; set; } = string.Empty;

        [TempData]
        public string? PopupMessage { get; set; }

        public IActionResult OnGet()
        {
            string? token = Request.Cookies["jwt"];

            if (string.IsNullOrEmpty(token))
                return Page();

            var principal = Manager.JwtService.ValidateToken(token);

            if (principal != null)
                return RedirectToPage("/Profile");

            Response.Cookies.Delete("jwt");

            return Page();
        }

        public IActionResult OnPost()
        {
            try
            {
                var authResp = Manager.UserRepository.Authenticate(Login, Password);

                if (!authResp.IsSuccess)
                {
                    PopupMessage = authResp.Message;
                    return RedirectToPage();
                }

                var user = JsonSerializer.Deserialize<User>(authResp.Message);

                if (user == null)
                {
                    PopupMessage = "Ошибка получения данных пользователя";
                    return RedirectToPage();
                }

                var response = Manager.UserRepository.ValidateLogin(Login);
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

                var mailResponse = Manager.MailService.SendCode(user.Email.Trim());

                if (!mailResponse.IsSuccess)
                {
                    PopupMessage = mailResponse.Message ?? "Ошибка при отправке письма";
                    return RedirectToPage();
                }
                Response.Cookies.Append("action", "login");
                Response.Cookies.Append("login", Login);
                Response.Cookies.Append("email", user.Email);
                Response.Cookies.Append("password", Password);

                return RedirectToPage("/ConfirmEmail");
            }
            catch (Exception ex)
            {
                PopupMessage = ex.ToString();
                return RedirectToPage();
            }
        }
    }
}