using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc;

namespace Wasaeq_Express_GUI.Pages.Admin
{
    public class TicketsModel : PageModel
    {
        [BindProperty(SupportsGet = true)]
        public string? Search { get; set; }

        [BindProperty(SupportsGet = true)]
        public string? Category { get; set; }

        [BindProperty(SupportsGet = true)]
        public string? Status { get; set; }

        public void OnGet()
        {
            // No database query is performed in Phase 1.
        }
    }
}
