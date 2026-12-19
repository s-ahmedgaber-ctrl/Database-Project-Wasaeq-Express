using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System;
using System.Text;

namespace Wasaeq_Express_GUI.Pages.Client
{
    public class LegalAuthorizationModel : PageModel
    {
        public string? Notice { get; private set; }

        public void OnGet()
        {
            // Database queries will be added during integration.
        }

        public IActionResult OnPost()
        {
            Notice = "Authorization service is not connected. Nothing was signed.";
            return Page();
        }

        public IActionResult OnPostOtp()
        {
            Notice = "OTP service is not connected. No code was sent.";
            return Page();
        }

        public IActionResult OnPostPreview()
        {
            Notice = "No authorization record is available to preview.";
            return Page();
        }
    }
}
