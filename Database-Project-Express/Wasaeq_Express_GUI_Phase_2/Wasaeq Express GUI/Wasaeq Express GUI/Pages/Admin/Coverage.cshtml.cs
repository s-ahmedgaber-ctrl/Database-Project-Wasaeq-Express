using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc;

namespace Wasaeq_Express_GUI.Pages.Admin
{
    public class CoverageModel : PageModel
    {
        [BindProperty]
        public string? Kind { get; set; } = "agency";

        [BindProperty]
        public string? Name { get; set; }

        [BindProperty]
        public string? Zone { get; set; }

        [BindProperty]
        public string? Hours { get; set; }

        [BindProperty]
        public int? Time { get; set; }

        [BindProperty]
        public decimal? Fee { get; set; }

        [BindProperty]
        public string[]? Types { get; set; }

        [BindProperty]
        public string? Districts { get; set; }

        public string? Notice { get; private set; }

        public void OnGet()
        {
        }

        public IActionResult OnPost()
        {
            // Phase 1: keep the form visible, but do not write any records.
            Notice = "Database not connected. Changes cannot be saved.";
            return Page();
        }
    }
}
