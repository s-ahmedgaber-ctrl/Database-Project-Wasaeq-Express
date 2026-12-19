using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc;

namespace Wasaeq_Express_GUI.Pages.Admin
{
    public class DocumentsModel : PageModel
    {
        [BindProperty]
        public string? DocumentName { get; set; }

        [BindProperty]
        public decimal? BaseFee { get; set; }

        [BindProperty]
        public decimal? StandardFee { get; set; }

        [BindProperty]
        public decimal? ExpressFee { get; set; }

        [BindProperty]
        public string? Requirements { get; set; }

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
