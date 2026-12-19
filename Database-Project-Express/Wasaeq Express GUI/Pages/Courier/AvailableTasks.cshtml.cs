using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System;
using System.Text;

namespace Wasaeq_Express_GUI.Pages.Courier
{
    public class AvailableTasksModel : PageModel
    {
        [BindProperty(SupportsGet = true)]
        public string? Search { get; set; }

        [BindProperty(SupportsGet = true)]
        public string? Zone { get; set; }

        [BindProperty(SupportsGet = true)]
        public string? Speed { get; set; }

        [BindProperty(SupportsGet = true)]
        public string? Document { get; set; }

        public string? Notice { get; private set; }

        public void OnGet()
        {
            // Database queries will be added during integration.
        }
    }
}
