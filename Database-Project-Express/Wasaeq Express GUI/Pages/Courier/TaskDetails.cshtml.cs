using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System;
using System.Text;

namespace Wasaeq_Express_GUI.Pages.Courier
{
    public class TaskDetailsModel : PageModel
    {
        public string? Notice { get; private set; }

        public void OnGet()
        {
            // Database queries will be added during integration.
        }
    }
}
