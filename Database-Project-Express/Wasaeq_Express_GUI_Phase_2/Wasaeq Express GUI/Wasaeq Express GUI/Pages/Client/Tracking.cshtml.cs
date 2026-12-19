using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System;
using System.Text;

namespace Wasaeq_Express_GUI.Pages.Client
{
    public class TrackingModel : PageModel
    {
        [BindProperty(SupportsGet = true)]
        public string? Search { get; set; }

        public string? Notice { get; private set; }

        public void OnGet()
        {
            if (!string.IsNullOrWhiteSpace(Search))
            {
                Notice = "Database not connected. Tracking is unavailable.";
            }
        }
    }
}
