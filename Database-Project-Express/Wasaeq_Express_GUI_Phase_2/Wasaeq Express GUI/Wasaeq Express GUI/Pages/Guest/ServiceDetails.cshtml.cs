using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System;
using System.Text;

namespace Wasaeq_Express_GUI.Pages.Guest
{
    public class ServiceDetailsModel : PageModel
    {
        [BindProperty(SupportsGet = true)]
        public string? City { get; set; }

        [BindProperty(SupportsGet = true)]
        public string? District { get; set; }

        public string? Notice { get; private set; }

        public void OnGet()
        {
            // Database queries will be added during integration.
        }
    }
}
