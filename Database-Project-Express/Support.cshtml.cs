using System;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using WasaeqExpress.Data;

namespace Wasaeq_Express_GUI.Pages.Client
{
    public class SupportModel : PageModel
    {
        private readonly Database _db;

        public SupportModel(Database db)
        {
            _db = db;
        }

        [BindProperty(SupportsGet = true)]
        public int ClientId { get; set; } = 27;

        [BindProperty(SupportsGet = true)]
        public string? Status { get; set; }

        [BindProperty]
        public int SelectedRequestNo { get; set; }

        [BindProperty]
        public int OverallRating { get; set; }

        [BindProperty]
        public int? AgencyRating { get; set; }

        [BindProperty]
        public int? CourierRating { get; set; }

        [BindProperty]
        public int? EaseRating { get; set; }

        [BindProperty]
        public string? Comments { get; set; }

        public string? Notice { get; private set; }
        public bool NoticeIsError { get; private set; }

        public List<EligibleRequestItem> EligibleRequests { get; private set; } = new();
        public List<SupportTicketItem> Tickets { get; private set; } = new();

        public async Task OnGetAsync(int? clientId)
        {
            if (clientId.HasValue && clientId.Value > 0)
                ClientId = clientId.Value;

            await LoadDataAsync();
        }

        public async Task<IActionResult> OnPostReviewAsync(int? clientId)
        {
            if (clientId.HasValue && clientId.Value > 0)
                ClientId = clientId.Value;

            if (SelectedRequestNo <= 0 || OverallRating < 1 || OverallRating > 5)
            {
                NoticeIsError = true;
                Notice = "Please choose a delivered request and an overall rating (1 to 5).";
                await LoadDataAsync();
                return Page();
            }

            try
            {
                const string checkSql = @"
SELECT TOP 1 r.request_no
FROM Wasaeq.SERVICE_REQUEST r
WHERE r.request_no = @req_no
  AND r.client_user_id = @client_id
  AND LOWER(LTRIM(RTRIM(r.request_status))) = 'delivered'
  AND NOT EXISTS (
      SELECT 1 FROM Wasaeq.FEEDBACK_REVIEW f WHERE f.request_no = r.request_no
  );";

                var eligible = await _db.QueryAsync(checkSql, p =>
                {
                    p.Add("@req_no", SqlDbType.Int).Value = SelectedRequestNo;
                    p.Add("@client_id", SqlDbType.Int).Value = ClientId;
                });

                if (eligible.Rows.Count == 0)
                {
                    NoticeIsError = true;
                    Notice = $"Request #{SelectedRequestNo} is not eligible for review (must be Delivered and not already reviewed).";
                    await LoadDataAsync();
                    return Page();
                }

                const string insertSql = @"
INSERT INTO Wasaeq.FEEDBACK_REVIEW
    (request_no, client_user_id, overall_rating, agency_rating, courier_rating, ease_rating, comments, created_at)
VALUES
    (@req_no, @client_id, @overall, @agency, @courier, @ease, @comments, SYSUTCDATETIME());";

                await _db.ExecuteAsync(insertSql, p =>
                {
                    p.Add("@req_no", SqlDbType.Int).Value = SelectedRequestNo;
                    p.Add("@client_id", SqlDbType.Int).Value = ClientId;
                    p.Add("@overall", SqlDbType.Int).Value = OverallRating;
                    p.Add("@agency", SqlDbType.Int).Value = (object?)AgencyRating ?? DBNull.Value;
                    p.Add("@courier", SqlDbType.Int).Value = (object?)CourierRating ?? DBNull.Value;
                    p.Add("@ease", SqlDbType.Int).Value = (object?)EaseRating ?? DBNull.Value;
                    p.Add("@comments", SqlDbType.NVarChar, 1000).Value =
                        string.IsNullOrWhiteSpace(Comments) ? DBNull.Value : Comments.Trim();
                });

                NoticeIsError = false;
                Notice = $"Review submitted for Request #{SelectedRequestNo}.";
                Comments = null;
            }
            catch (SqlException ex)
            {
                NoticeIsError = true;
                Notice = $"Database error while saving review: {ex.Message}";
            }

            await LoadDataAsync();
            return Page();
        }

        private async Task LoadDataAsync()
        {
            var normalizedFilter = string.IsNullOrWhiteSpace(Status) ? "Open" : Status.Trim();
            Status = normalizedFilter;

            try
            {
                const string eligibleSql = @"
SELECT r.request_no, r.request_status
FROM Wasaeq.SERVICE_REQUEST r
WHERE r.client_user_id = @client_id
  AND LOWER(LTRIM(RTRIM(r.request_status))) = 'delivered'
  AND NOT EXISTS (
      SELECT 1 FROM Wasaeq.FEEDBACK_REVIEW f WHERE f.request_no = r.request_no
  )
ORDER BY r.request_no DESC;";

                var reqDt = await _db.QueryAsync(eligibleSql, p =>
                {
                    p.Add("@client_id", SqlDbType.Int).Value = ClientId;
                });

                EligibleRequests.Clear();
                foreach (DataRow row in reqDt.Rows)
                {
                    EligibleRequests.Add(new EligibleRequestItem
                    {
                        RequestNo = Convert.ToInt32(row["request_no"]),
                        Status = row["request_status"]?.ToString() ?? "Delivered"
                    });
                }
                if (SelectedRequestNo == 0 && EligibleRequests.Count > 0)
                    SelectedRequestNo = EligibleRequests[0].RequestNo;
            }
            catch
            {
                EligibleRequests.Clear();
            }

            try
            {
                const string ticketSql = @"
SELECT ticket_id, ticket_type, subject, status, created_at, request_no
FROM Wasaeq.SUPPORT_TICKET
WHERE client_user_id = @client_id
  AND (
      @status_filter = 'All'
      OR (@status_filter = 'Closed' AND LOWER(status) IN ('closed', 'resolved'))
      OR (@status_filter = 'Open' AND LOWER(status) NOT IN ('closed', 'resolved'))
  )
ORDER BY ticket_id DESC;";

                var tDt = await _db.QueryAsync(ticketSql, p =>
                {
                    p.Add("@client_id", SqlDbType.Int).Value = ClientId;
                    p.Add("@status_filter", SqlDbType.VarChar, 20).Value = normalizedFilter;
                });

                Tickets.Clear();
                foreach (DataRow row in tDt.Rows)
                {
                    Tickets.Add(new SupportTicketItem
                    {
                        TicketId = Convert.ToInt32(row["ticket_id"]),
                        TicketType = row["ticket_type"]?.ToString() ?? "General",
                        Subject = row["subject"]?.ToString() ?? "(No subject)",
                        Status = row["status"]?.ToString() ?? "Open",
                        RequestNo = row["request_no"] == DBNull.Value ? null : Convert.ToInt32(row["request_no"]),
                        CreatedAt = row["created_at"] == DBNull.Value ? null : Convert.ToDateTime(row["created_at"])
                    });
                }
            }
            catch (SqlException ex)
            {
                NoticeIsError = true;
                Notice = $"Could not load support tickets: {ex.Message}";
            }
        }

        public sealed class EligibleRequestItem
        {
            public int RequestNo { get; set; }
            public string Status { get; set; } = string.Empty;
        }

        public sealed class SupportTicketItem
        {
            public int TicketId { get; set; }
            public string TicketType { get; set; } = string.Empty;
            public string Subject { get; set; } = string.Empty;
            public string Status { get; set; } = string.Empty;
            public int? RequestNo { get; set; }
            public DateTime? CreatedAt { get; set; }
        }
    }
}