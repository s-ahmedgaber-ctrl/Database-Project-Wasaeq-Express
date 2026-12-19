using System.Data.Common;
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

        [BindProperty] public string? Street { get; set; }
        [BindProperty] public string? District { get; set; }
        [BindProperty] public string? City { get; set; }

        [BindProperty] public string? CurrentPassword { get; set; }
        [BindProperty] public string? NewPassword { get; set; }
        [BindProperty] public string? ConfirmNewPassword { get; set; }

        public string? Notice { get; private set; }
        public bool IsSuccess { get; private set; }

        public void OnGet() => Load();

        private void Load()
        {
            try
            {
                var u = _users.FindById(User.GetUserId());
                if (u == null) return;
                FullName = u.FullName;
                Email = u.Email;
                Phone = u.Phone;
                NationalId = u.NationalId;
                Street = u.DefaultStreet;
                District = u.DefaultDistrict;
                City = u.DefaultCity;
            }
            catch (DbException)
            {
                Notice = "Your profile could not be loaded. Please try again later.";
            }
        }

        public IActionResult OnPost()
        {
            var id = User.GetUserId();   // always from the auth cookie, never from the form
            try
            {
                if (string.IsNullOrWhiteSpace(FullName) || string.IsNullOrWhiteSpace(Email) || !Email.Contains('@'))
                {
                    LoadReadOnly(id);
                    Notice = "Full name and a valid email are required.";
                    return Page();
                }
                if (FullName.Trim().Length > 100 || Email.Trim().Length > 100 || (Phone?.Trim().Length ?? 0) > 20)
                {
                    LoadReadOnly(id);
                    Notice = "Name and email must be at most 100 characters and phone at most 20.";
                    return Page();
                }

                var other = _users.FindByLogin(Email.Trim());
                if (other != null && other.UserId != id)
                {
                    LoadReadOnly(id);
                    Notice = "This email is already used by another account.";
                    return Page();
                }

                _users.UpdateProfile(id, FullName.Trim(), Phone?.Trim() ?? "", Email.Trim());
                Load();
                Notice = "Profile updated.";
                IsSuccess = true;
                return Page();
            }
            catch (DbException)
            {
                LoadReadOnly(id);
                Notice = "Your changes could not be saved. The email may already be in use, or the service is unavailable.";
                return Page();
            }
        }

        public IActionResult OnPostPassword()
        {
            var id = User.GetUserId();
            try
            {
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
            catch (DbException)
            {
                Notice = "The password could not be changed. Please try again later.";
                return Page();
            }
        }

        // Keeps the values the user typed, but refreshes the read-only national ID.
        private void LoadReadOnly(int id)
        {
            try { NationalId = _users.FindById(id)?.NationalId ?? ""; }
            catch (DbException) { /* national ID stays blank */ }
        }

        public IActionResult OnPostAddress()
        {
            var id = User.GetUserId();
            if (string.IsNullOrWhiteSpace(Street) || string.IsNullOrWhiteSpace(District) || string.IsNullOrWhiteSpace(City))
            {
                LoadReadOnly(id);
                Notice = "Street, district and city are all required.";
                return Page();
            }
            if (Street.Trim().Length > 100 || District.Trim().Length > 100 || City.Trim().Length > 100)
            {
                LoadReadOnly(id);
                Notice = "Each address field must be at most 100 characters.";
                return Page();
            }

            try
            {
                _users.UpdateAddress(id, Street.Trim(), District.Trim(), City.Trim());
                Load();
                Notice = "Default address saved.";
                IsSuccess = true;
                return Page();
            }
            catch (DbException)
            {
                LoadReadOnly(id);
                Notice = "The address could not be saved. Please try again later.";
                return Page();
            }
        }
    }
}
