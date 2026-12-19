using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System;
using System.Text;

namespace Wasaeq_Express_GUI.Pages.Courier
{
    public class ProfileModel : PageModel
    {
        public decimal WeekEarnings { get; private set; }

        public decimal MonthEarnings { get; private set; }

        public string? Notice { get; private set; }

        public void OnGet()
        {
            // Database queries will be added during integration.
        }

        public IActionResult OnPost()
        {
            Notice = "Database not connected. No courier profile changes were saved.";
            return Page();
        }

        public IActionResult OnPostPassword()
        {
            Notice = "Password changes are unavailable until authentication is connected.";
            return Page();
        }
    }
}
