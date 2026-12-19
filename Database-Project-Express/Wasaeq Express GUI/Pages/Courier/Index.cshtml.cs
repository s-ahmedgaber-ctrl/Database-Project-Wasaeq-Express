using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System;
using System.Text;

namespace Wasaeq_Express_GUI.Pages.Courier
{
    public class IndexModel : PageModel
    {
        [BindProperty]
        public string? Duty { get; set; }

        public int TasksToday { get; private set; }

        public decimal EarningsToday { get; private set; }

        public int CompletedThisMonth { get; private set; }

        public string? Notice { get; private set; }

        public void OnGet()
        {
            // Database queries will be added during integration.
        }

        public IActionResult OnPost()
        {
            Notice = "Database not connected. Duty status was not changed.";
            return Page();
        }
    }
}
