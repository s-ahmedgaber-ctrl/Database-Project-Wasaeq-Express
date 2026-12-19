using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc;

namespace Wasaeq_Express_GUI.Pages.Admin
{
    public class User_ManagementModel : PageModel
    {
        [BindProperty(SupportsGet = true)]
        public string? Search { get; set; }

        [BindProperty(SupportsGet = true)]
        public string? Role { get; set; }

        [BindProperty(SupportsGet = true)]
        public string? Verification { get; set; }

        public void OnGet()
        {
            // No database query is performed in Phase 1.
        }
    }
}
