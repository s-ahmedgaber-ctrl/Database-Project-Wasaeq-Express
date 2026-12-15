using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System;
using System.Text;

namespace Wasaeq_Express_GUI.Pages.Guest
{
    public class IndexModel : PageModel
    {
        [BindProperty(SupportsGet = true)]
        public string? Search { get; set; }

        [BindProperty(SupportsGet = true)]
        public string? Area { get; set; }

        public string? Notice { get; private set; }

        public void OnGet()
        {
            if (!string.IsNullOrWhiteSpace(Search) || !string.IsNullOrWhiteSpace(Area))
            {
                Notice = "Database not connected. Availability cannot be checked.";
            }
        }
    }
}
