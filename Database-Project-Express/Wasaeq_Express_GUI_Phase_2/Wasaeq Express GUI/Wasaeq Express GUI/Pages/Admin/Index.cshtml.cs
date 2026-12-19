using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Wasaeq_Express_GUI.Pages.Admin
{
    public class IndexModel : PageModel
    {
        // No records have been loaded. These are empty-state values, not live statistics.
        public int ActiveCouriers { get; private set; }
        public int TotalRequests { get; private set; }
        public decimal TodayIncome { get; private set; }
        public int PendingRequests { get; private set; }
        public int CompletedRequests { get; private set; }
        public int PendingApprovals { get; private set; }

        public void OnGet()
        {
            // Load the dashboard statistics here after SQL Server integration.
        }
    }
}
