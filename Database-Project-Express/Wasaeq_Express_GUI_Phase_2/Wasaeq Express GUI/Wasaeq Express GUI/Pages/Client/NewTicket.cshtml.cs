using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System;
using System.Text;

namespace Wasaeq_Express_GUI.Pages.Client
{
    public class NewTicketModel : PageModel
    {
        public string? Notice { get; private set; }

        public void OnGet()
        {
            // Database queries will be added during integration.
        }

        public IActionResult OnPost()
        {
            Notice = "Database not connected. No support ticket was submitted.";
            return Page();
        }
    }
}
