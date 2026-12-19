using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc;

namespace Wasaeq_Express_GUI.Pages.Admin
{
    public class AccountsModel : PageModel
    {
        [BindProperty]
        public string? FullName { get; set; }

        [BindProperty]
        public string? Username { get; set; }

        public string? Notice { get; private set; }

        public void OnGet()
        {
        }

        public IActionResult OnPost()
        {
            // Phase 1: no administrator or credential is stored.
            // Password inputs have no name, so they are not submitted.
            Notice = "Database not connected. Changes cannot be saved.";
            return Page();
        }
    }
}
