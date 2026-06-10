using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Text.Json;

namespace HisCar.Pages
{
    public class ConfirmEmailModel : PageModel
    {
        [BindProperty]
        public int? Code { get; set; } = null;

        [TempData]
        public string EmailAddress { get; set; } = "";

        [TempData]
        public string? PopupMessage { get; set; }

        public IActionResult OnGet()
        {
            EmailAddress = Request.Cookies["email"] ?? "";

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
            string token = "";
            try
            {
                string? action = Request.Cookies["action"];
                if(action == "reg")
                {
                    string? login = Request.Cookies["login"];
                    string? email = Request.Cookies["email"];
                    string? password = Request.Cookies["password"];

                    if (string.IsNullOrWhiteSpace(login) || string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
                    {
                        PopupMessage = "Данные регистрации потеряны";
                        return RedirectToPage("/Register");
                    }

                    var response = Manager.MailService.CheckCode(email, Convert.ToInt32(Code));

                    if (!response.IsSuccess) 
                    {
                        PopupMessage = response.Message;
                        return RedirectToPage();
                    }

                    var newUser = new User
                    {
                        Login = login.Trim(),
                        Email = email.Trim()
                    };

                    response = Manager.UserRepository.Add(newUser, password);
                    if (!response.IsSuccess)
                    {
                        PopupMessage = response.Message;
                        return RedirectToPage();
                    }

                    Response.Cookies.Delete("login");
                    Response.Cookies.Delete("email");
                    Response.Cookies.Delete("password");
                    Response.Cookies.Delete("action");

                    token = Manager.JwtService.GenerateToken(newUser);
                }
                else if(action == "login")
                {
                    string? login = Request.Cookies["login"];
                    string? password = Request.Cookies["password"];

                    if (string.IsNullOrWhiteSpace(login) || string.IsNullOrWhiteSpace(password))
                    {
                        PopupMessage = "Данные входа потеряны";
                        return RedirectToPage("/Login");
                    }

                    var authResp = Manager.UserRepository.Authenticate(login, password);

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

                    var response = Manager.MailService.CheckCode(user.Email, Convert.ToInt32(Code));

                    if (!response.IsSuccess)
                    {
                        PopupMessage = response.Message;
                        return RedirectToPage();
                    }

                    Response.Cookies.Delete("login");
                    Response.Cookies.Delete("password");
                    Response.Cookies.Delete("action");

                    token = Manager.JwtService.GenerateToken(user);
                }

                Response.Cookies.Append(
                    "jwt",
                    token,
                    new CookieOptions
                    {
                        HttpOnly = true,
                        Expires = DateTimeOffset.UtcNow.AddDays(7)
                    });

                

                return RedirectToPage("/Index");
            }
            catch (Exception ex)
            {
                PopupMessage = ex.Message;
                return RedirectToPage();
            }
        }
    }
}