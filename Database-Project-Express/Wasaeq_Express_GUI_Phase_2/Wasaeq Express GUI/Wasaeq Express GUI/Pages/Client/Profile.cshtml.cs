using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Wasaeq_Express_GUI.Services;

namespace Wasaeq_Express_GUI.Pages.Client
{
    public class ProfileModel : PageModel
    {
        private readonly IUserStore _users;

        public ProfileModel(IUserStore users) => _users = users;

        [BindProperty] public string? FullName { get; set; }
        [BindProperty] public string? Email { get; set; }
        [BindProperty] public string? Phone { get; set; }
        public string NationalId { get; private set; } = "";   // read-only

        [BindProperty] public string? CurrentPassword { get; set; }
        [BindProperty] public string? NewPassword { get; set; }
        [BindProperty] public string? ConfirmNewPassword { get; set; }

        public string? Notice { get; private set; }
        public bool IsSuccess { get; private set; }

        public void OnGet() => Load();

        private void Load()
        {
            var u = _users.FindById(User.GetUserId());
            if (u == null) return;
            FullName = u.FullName;
            Email = u.Email;
            Phone = u.Phone;
            NationalId = u.NationalId;
        }

        public IActionResult OnPost()
        {
            var id = User.GetUserId();   // always from the auth cookie, never from the form
            if (string.IsNullOrWhiteSpace(FullName) || string.IsNullOrWhiteSpace(Email) || !Email.Contains('@'))
            {
                var current = _users.FindById(id);
                NationalId = current?.NationalId ?? "";
                Notice = "Full name and a valid email are required.";
                return Page();
            }

            var other = _users.FindByLogin(Email.Trim());
            if (other != null && other.UserId != id)
            {
                NationalId = _users.FindById(id)?.NationalId ?? "";
                Notice = "This email is already used by another account.";
                return Page();
            }

            _users.UpdateProfile(id, FullName.Trim(), Phone?.Trim() ?? "", Email.Trim());
            Load();
            Notice = "Profile updated.";
            IsSuccess = true;
            return Page();
        }

        public IActionResult OnPostPassword()
        {
            var id = User.GetUserId();
            var u = _users.FindById(id);
            Load();

            if (u == null || string.IsNullOrEmpty(CurrentPassword) ||
                !PasswordHasher.Verify(CurrentPassword, u.PasswordHash))
            {
                Notice = "Current password is incorrect.";
                return Page();
            }
            if (string.IsNullOrEmpty(NewPassword) || NewPassword.Length < 8)
            {
                Notice = "New password must be at least 8 characters.";
                return Page();
            }
            if (NewPassword != ConfirmNewPassword)
            {
                Notice = "New passwords do not match.";
                return Page();
            }

            _users.SetPassword(id, PasswordHasher.Hash(NewPassword));
            Notice = "Password changed successfully.";
            IsSuccess = true;
            return Page();
        }

        public IActionResult OnPostAddress()
        {
            Load();
            Notice = "Saved addresses will be available once the database is connected.";
            return Page();
        }
    }
}
