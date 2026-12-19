using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Wasaeq_Express_GUI.Services;

namespace Wasaeq_Express_GUI.Pages.Guest
{
    public class RegisterModel : PageModel
    {
        private readonly IUserStore _users;

        public RegisterModel(IUserStore users) => _users = users;

        [BindProperty, Required(ErrorMessage = "Full name is required."), StringLength(100)]
        public string FullName { get; set; } = "";

        [BindProperty, Required(ErrorMessage = "Email is required."), EmailAddress(ErrorMessage = "Invalid email address.")]
        public string Email { get; set; } = "";

        [BindProperty, Phone(ErrorMessage = "Invalid phone number.")]
        public string? Phone { get; set; }

        [BindProperty, Required(ErrorMessage = "National ID is required."),
         RegularExpression(@"^\d{14}$", ErrorMessage = "National ID must be 14 digits.")]
        public string NationalId { get; set; } = "";

        [BindProperty, Required(ErrorMessage = "Password is required."),
         MinLength(8, ErrorMessage = "Password must be at least 8 characters.")]
        public string Password { get; set; } = "";

        [BindProperty, Required(ErrorMessage = "Please confirm the password."),
         Compare(nameof(Password), ErrorMessage = "Passwords do not match.")]
        public string ConfirmPassword { get; set; } = "";

        [BindProperty] public bool Terms { get; set; }

        public string? Notice { get; private set; }

        public void OnGet() { }

        public IActionResult OnPost()
        {
            if (!Terms)
                ModelState.AddModelError(nameof(Terms), "You must accept the terms and privacy policy.");
            if (!ModelState.IsValid)
                return Page();

            if (_users.EmailOrNationalIdExists(Email.Trim(), NationalId.Trim()))
            {
                Notice = "An account with this email or national ID already exists.";
                return Page();
            }

            // Guests can only create Client accounts; the store forces role = Client and status = Pending.
            _users.CreateClient(new UserRecord
            {
                FullName = FullName.Trim(),
                Email = Email.Trim(),
                Phone = Phone?.Trim() ?? "",
                NationalId = NationalId.Trim(),
                PasswordHash = PasswordHasher.Hash(Password)
            });

            return RedirectToPage("/Guest/Login", new { registered = true });
        }
    }
}
