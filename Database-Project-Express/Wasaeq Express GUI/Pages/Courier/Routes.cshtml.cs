using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System;
using System.Text;

namespace Wasaeq_Express_GUI.Pages.Courier
{
    public class RoutesModel : PageModel
    {
        [BindProperty(SupportsGet = true)]
        public DateTime? Date { get; set; } = DateTime.Today;

        public string? Notice { get; private set; }

        public void OnGet()
        {
            if (!ModelState.IsValid)
            {
                Notice = "Enter a valid route date.";
            }
        }
    }
}
