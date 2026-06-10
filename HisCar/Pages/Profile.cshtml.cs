using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Security.Claims;

namespace HisCar.Pages
{
    public class ProfileModel : PageModel
    {
        public bool IsAuthenticated { get; set; }
        public string Login { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;

        public IActionResult OnGet()
        {
            var token = Request.Cookies["hc_jwt"];
            if (string.IsNullOrEmpty(token))
            {
                IsAuthenticated = false;
                return Page();
            }

            var principal = Manager.JwtService.ValidateToken(token);
            if (principal == null)
            {
                IsAuthenticated = false;
                return Page();
            }

            IsAuthenticated = true;
            Login = principal.FindFirst("login")?.Value ?? string.Empty;
            Role = principal.FindFirst(ClaimTypes.Role)?.Value ?? string.Empty;

            return Page();
        }

        public IActionResult OnPostLogout()
        {
            Response.Cookies.Delete("hc_jwt");
            return RedirectToPage("/Index");
        }
    }
}
