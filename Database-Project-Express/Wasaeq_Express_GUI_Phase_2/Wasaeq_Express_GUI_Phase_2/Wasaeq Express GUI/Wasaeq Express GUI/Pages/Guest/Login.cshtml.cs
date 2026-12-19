using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using System.Data.Common;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Wasaeq_Express_GUI.Services;

namespace Wasaeq_Express_GUI.Pages.Guest
{
    public class LoginModel : PageModel
    {
        private readonly IUserStore _users;

        public LoginModel(IUserStore users) => _users = users;

        [BindProperty] public string? Username { get; set; }
        [BindProperty] public string? Password { get; set; }

        public string? Notice { get; private set; }
        public bool IsSuccess { get; private set; }

        public void OnGet(bool registered = false)
        {
            if (registered)
            {
                Notice = "Account created. Please wait for admin approval before logging in.";
                IsSuccess = true;
            }
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (string.IsNullOrWhiteSpace(Username) || string.IsNullOrEmpty(Password))
            {
                Notice = "Please enter your email and password.";
                return Page();
            }

            UserRecord? user;
            try
            {
                user = _users.FindByLogin(Username.Trim());
            }
            catch (DbException)
            {
                Notice = "The service is temporarily unavailable. Please try again later.";
                return Page();
            }

            if (user == null || !PasswordHasher.Verify(Password, user.PasswordHash))
            {
                Notice = "Invalid email or password.";
                return Page();
            }

            if (user.AccountStatus != "Active")
            {
                Notice = user.AccountStatus switch
                {
                    "Pending" => "Your account is awaiting admin approval.",
                    "Suspended" => "Your account is suspended. Please contact support.",
                    "Rejected" => "Your registration was rejected.",
                    _ => "This account cannot log in."
                };
                return Page();
            }

            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, user.UserId.ToString()),
                new(ClaimTypes.Name, user.FullName),
                new(ClaimTypes.Role, user.Role)
            };
            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            await HttpContext.SignInAsync(new ClaimsPrincipal(identity));

            return user.Role switch
            {
                "Admin" => RedirectToPage("/Admin/Index"),
                "Courier" => RedirectToPage("/Courier/Index"),
                _ => RedirectToPage("/Client/Index")
            };
        }

        public IActionResult OnPostForgot()
        {
            Notice = "Password recovery is not connected.";
            return Page();
        }

        public async Task<IActionResult> OnPostLogoutAsync()
        {
            await HttpContext.SignOutAsync();
            return RedirectToPage("/Guest/Login");
        }
    }
}
