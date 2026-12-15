using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System;
using System.Text;

namespace Wasaeq_Express_GUI.Pages.Client
{
    public class PaymentsModel : PageModel
    {
        public decimal TotalPaid { get; private set; }

        public decimal Refunds { get; private set; }

        public string LastPayment { get; private set; } = "—";

        [BindProperty(SupportsGet = true)]
        public string? Search { get; set; }

        [BindProperty(SupportsGet = true)]
        public string? Status { get; set; }

        [BindProperty(SupportsGet = true)]
        public string? Method { get; set; }

        public string? Notice { get; private set; }

        public void OnGet()
        {
            // Database queries will be added during integration.
        }

        public IActionResult OnGetExport()
        {
            var report = new StringBuilder();
            report.AppendLine("Wasaeq Express - empty report (database not connected)");
            report.AppendLine("Payment ID,Request ID,Date,Method,Amount,Status");
            return File(Encoding.UTF8.GetBytes(report.ToString()),
                "text/csv", "wasaeq-empty-payments.csv");
        }
    }
}
