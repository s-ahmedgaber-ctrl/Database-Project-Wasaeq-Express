using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Text;

namespace Wasaeq_Express_GUI.Pages.Admin
{
    public class AnalyticsModel : PageModel
    {
        [BindProperty(SupportsGet = true)]
        public DateTime? Start { get; set; }

        [BindProperty(SupportsGet = true)]
        public DateTime? End { get; set; }

        [BindProperty(SupportsGet = true)]
        public string? Zone { get; set; }

        // Empty-state statistics until the database is connected.
        public decimal TotalRevenue { get; private set; }
        public string AverageProcessing { get; private set; } = "N/A";
        public int CompletedRequests { get; private set; }
        public int RefundRequests { get; private set; }
        public string? Notice { get; private set; }

        public void OnGet()
        {
            ValidateDates();
        }

        private bool ValidateDates()
        {
            if (!ModelState.IsValid)
            {
                Notice = "Enter valid dates.";
                return false;
            }
            if (Start.HasValue && End.HasValue && Start.Value > End.Value)
            {
                Notice = "Start date must be before or equal to end date.";
                return false;
            }
            return true;
        }

        public IActionResult OnGetExport()
        {
            if (!ValidateDates())
            {
                return Page();
            }

            // Only an empty report is exported in Phase 1.
            var report = new StringBuilder();
            report.AppendLine("Wasaeq Express - empty report (database not connected)");
            report.AppendLine("Start date," + (Start?.ToString("yyyy-MM-dd") ?? "All"));
            report.AppendLine("End date," + (End?.ToString("yyyy-MM-dd") ?? "All"));
            report.AppendLine("Zone,All");
            report.AppendLine("Metric,Value");
            report.AppendLine("Total revenue,0.00 EGP");
            report.AppendLine("Average processing,N/A");
            report.AppendLine("Completed requests,0");
            report.AppendLine("Refund requests,0");
            report.AppendLine();
            report.AppendLine("Document,Requests");
            report.AppendLine();
            report.AppendLine("Hour,Requests");

            return File(Encoding.UTF8.GetBytes(report.ToString()),
                "text/csv", "wasaeq-empty-report.csv");
        }
    }
}
