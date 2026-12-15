using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System;
using System.Text;

namespace Wasaeq_Express_GUI.Pages.Guest
{
    public class LoginModel : PageModel
    {
        public string? Notice { get; private set; }

        public void OnGet()
        {
            // Database queries will be added during integration.
        }

        public IActionResult OnPost()
        {
            Notice = "Authentication is not connected. No login was performed.";
            return Page();
        }

        public IActionResult OnPostForgot()
        {
            Notice = "Password recovery is not connected.";
            return Page();
        }
    }
}
