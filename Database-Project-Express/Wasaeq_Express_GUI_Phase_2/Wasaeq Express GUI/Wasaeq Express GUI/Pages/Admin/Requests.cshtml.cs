using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc;

namespace Wasaeq_Express_GUI.Pages.Admin
{
    public class RequestsModel : PageModel
    {
        [BindProperty(SupportsGet = true)]
        public string? Search { get; set; }

        [BindProperty(SupportsGet = true)]
        public string? Status { get; set; }

        [BindProperty(SupportsGet = true)]
        public string? Zone { get; set; }

        [BindProperty(SupportsGet = true)]
        public string? Id { get; set; }

        public void OnGet()
        {
            // No database query is performed in Phase 1.
        }
    }
}
