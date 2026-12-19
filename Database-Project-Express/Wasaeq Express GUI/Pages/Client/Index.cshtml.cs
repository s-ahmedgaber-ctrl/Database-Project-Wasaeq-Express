using System.Data;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Wasaeq_Express_GUI.Data;

namespace Wasaeq_Express_GUI.Pages.Client
{
    public class IndexModel : PageModel
    {
        // TEMPORARY: until Ahmed's login is merged, the dashboard shows client 18 (has active requests in T18.sql).
        // Then replace this with:  int clientId = User.GetUserId();
        private const int TestClientId = 18;

        // Request lifecycle, in order (same values as SERVICE_REQUEST.current_status and STATUS_LOG.status).
        public static readonly string[] Stages =
        {
            "Submitted", "Courier Assigned", "Attachments Verified", "At Registry Office",
            "Document Issued", "Out for Delivery", "Delivered"
        };

        public string? Notice { get; private set; }
        public string ClientName { get; private set; } = "";
        public int ClientId { get; private set; }

        // The 4 stat cards
        public int PendingCount { get; private set; }
        public int ProcessingCount { get; private set; }
        public int CompletedCount { get; private set; }
        public string NextDelivery { get; private set; } = "—";
        public string NextDeliveryNote { get; private set; } = "";

        // "Request progress" panel: the client's most relevant active request (null if none)
        public RequestRow? ActiveRequest { get; private set; }

        // "Recent Requests" table: the latest 5 requests
        public List<RequestRow> RecentRequests { get; private set; } = new();

        public void OnGet()
        {
            ClientId = TestClientId;
            try
            {
                // 1) Client name for the welcome panel
                ClientName = Database.Scalar(
                    "SELECT full_name FROM Wasaeq.[USER] WHERE user_id = @clientId",
                    Database.P("@clientId", ClientId))?.ToString() ?? "";

                // 2) Counts for the stat cards
                var counts = Database.Query(@"
                    SELECT
                        COUNT(CASE WHEN current_status = 'Submitted' THEN 1 END) AS pending,
                        COUNT(CASE WHEN current_status IN ('Courier Assigned', 'Attachments Verified',
                                   'At Registry Office', 'Document Issued', 'Out for Delivery') THEN 1 END) AS processing,
                        COUNT(CASE WHEN current_status = 'Delivered' THEN 1 END) AS completed
                    FROM Wasaeq.SERVICE_REQUEST
                    WHERE client_user_id = @clientId",
                    Database.P("@clientId", ClientId));

                var c = counts.Rows[0];
                PendingCount = Convert.ToInt32(c["pending"]);
                ProcessingCount = Convert.ToInt32(c["processing"]);
                CompletedCount = Convert.ToInt32(c["completed"]);

                // 3) Active request: one already out for delivery first, otherwise the newest active one
                var active = Database.Query(@"
                    SELECT TOP 1 r.request_no, r.created_at, r.current_status, d.name AS doc_name,
                           a.agency_name, DATEADD(HOUR, t.max_hours, r.created_at) AS expected_at
                    FROM Wasaeq.SERVICE_REQUEST r
                    JOIN Wasaeq.DOCUMENT_TYPE d ON d.doc_type_id = r.doc_type_id
                    JOIN Wasaeq.DELIVERY_SPEED_TIER t ON t.tier_id = r.tier_id
                    LEFT JOIN Wasaeq.GOV_AGENCY a ON a.agency_id = r.agency_id
                    WHERE r.client_user_id = @clientId
                      AND r.current_status NOT IN ('Delivered', 'Cancelled')
                    ORDER BY CASE WHEN r.current_status = 'Out for Delivery' THEN 0 ELSE 1 END,
                             r.created_at DESC",
                    Database.P("@clientId", ClientId));

                if (active.Rows.Count > 0)
                {
                    ActiveRequest = ToRow(active.Rows[0]);
                    NextDelivery = ActiveRequest.DocumentName;
                    NextDeliveryNote = ActiveRequest.Status == "Out for Delivery"
                        ? "On the way to you"
                        : "Expected by " + ActiveRequest.ExpectedAt?.ToString("dd MMM yyyy, HH:mm");
                }

                // 4) Latest 5 requests
                var recent = Database.Query(@"
                    SELECT TOP 5 r.request_no, r.created_at, r.current_status, d.name AS doc_name,
                           a.agency_name, DATEADD(HOUR, t.max_hours, r.created_at) AS expected_at
                    FROM Wasaeq.SERVICE_REQUEST r
                    JOIN Wasaeq.DOCUMENT_TYPE d ON d.doc_type_id = r.doc_type_id
                    JOIN Wasaeq.DELIVERY_SPEED_TIER t ON t.tier_id = r.tier_id
                    LEFT JOIN Wasaeq.GOV_AGENCY a ON a.agency_id = r.agency_id
                    WHERE r.client_user_id = @clientId
                    ORDER BY r.created_at DESC",
                    Database.P("@clientId", ClientId));

                foreach (DataRow row in recent.Rows)
                    RecentRequests.Add(ToRow(row));
            }
            catch (Exception ex)
            {
                Notice = "Could not load your dashboard from the database: " + ex.Message;
            }
        }

        private RequestRow ToRow(DataRow row) => new RequestRow
        {
            RequestNo = Convert.ToInt32(row["request_no"]),
            Code = $"R{ClientId:000}-{Convert.ToInt32(row["request_no"]):00}",
            CreatedAt = Convert.ToDateTime(row["created_at"]),
            Status = row["current_status"].ToString() ?? "",
            DocumentName = row["doc_name"].ToString() ?? "",
            AgencyName = row["agency_name"] == DBNull.Value ? "Not assigned yet" : row["agency_name"].ToString() ?? "",
            ExpectedAt = row["expected_at"] == DBNull.Value ? null : Convert.ToDateTime(row["expected_at"])
        };

        /// <summary>CSS class for the status pill.</summary>
        public static string PillClass(string status) => status switch
        {
            "Delivered" => "pill good",
            "Cancelled" => "pill bad",
            "Submitted" => "pill warn",
            _ => "pill"
        };

        public class RequestRow
        {
            public int RequestNo { get; set; }
            public string Code { get; set; } = "";
            public DateTime CreatedAt { get; set; }
            public string Status { get; set; } = "";
            public string DocumentName { get; set; } = "";
            public string AgencyName { get; set; } = "";
            public DateTime? ExpectedAt { get; set; }
        }
    }
}
