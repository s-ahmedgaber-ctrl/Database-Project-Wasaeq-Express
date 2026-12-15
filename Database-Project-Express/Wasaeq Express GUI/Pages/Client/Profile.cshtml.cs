using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System;
using System.Text;

namespace Wasaeq_Express_GUI.Pages.Client
{
    public class ProfileModel : PageModel
    {
        public string? Notice { get; private set; }

        public void OnGet()
        {
            // Database queries will be added during integration.
        }

        public IActionResult OnPost()
        {
            Notice = "Database not connected. No profile changes were saved.";
            return Page();
        }

        public IActionResult OnPostAddress()
        {
            Notice = "Database not connected. No address was saved.";
            return Page();
        }
    }
}
