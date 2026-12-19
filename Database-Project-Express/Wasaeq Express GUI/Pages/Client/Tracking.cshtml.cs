using System.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Wasaeq_Express_GUI.Data;

namespace Wasaeq_Express_GUI.Pages.Client
{
    /// <summary>
    /// Live Request Tracking: find one of the client's requests (by ?no=3 or by typing R018-03)
    /// and show its progress, details, attachments and full STATUS_LOG history.
    /// </summary>
    public class TrackingModel : PageModel
    {
        [BindProperty(SupportsGet = true)] public string? Search { get; set; }
        [BindProperty(SupportsGet = true)] public int? No { get; set; }
        [BindProperty(SupportsGet = true)] public string? ReturnUrl { get; set; }

        public string? Notice { get; private set; }
        public bool Found { get; private set; }

        // Request details
        public string Code { get; private set; } = "";
        public string Status { get; private set; } = "";
        public string DocumentName { get; private set; } = "";
        public string AgencyName { get; private set; } = "";
        public string Address { get; private set; } = "";
        public string TierName { get; private set; } = "";
        public decimal Total { get; private set; }
        public DateTime CreatedAt { get; private set; }
        public DateTime ExpectedAt { get; private set; }
        public string CourierName { get; private set; } = "Not assigned yet";
        public bool CanChange { get; private set; }

        public DataTable History { get; private set; } = new();
        public DataTable Files { get; private set; } = new();

        // The client's active requests, offered as quick links when nothing is selected
        public DataTable Active { get; private set; } = new();

        public void OnGet()
        {
            ReturnUrl = ReturnTo.Get(ReturnUrl, "/Client/Index", "/Client/Tracking");
            try
            {
                int? requestNo = No ?? ClientRequests.ParseCode(Search);
                if (requestNo == null)
                {
                    if (!string.IsNullOrWhiteSpace(Search))
                        Notice = "Enter a request ID like R018-03.";
                    LoadActive();
                    return;
                }

                var req = Database.Query(@"
                    SELECT r.request_no, r.created_at, r.current_status, r.courier_user_id, r.total_amount,
                           r.delivery_street, r.delivery_district, r.delivery_city,
                           d.name AS doc_name, a.agency_name, t.tier_name,
                           DATEADD(HOUR, t.max_hours, r.created_at) AS expected_at,
                           cu.full_name AS courier_name
                    FROM Wasaeq.SERVICE_REQUEST r
                    JOIN Wasaeq.DOCUMENT_TYPE d ON d.doc_type_id = r.doc_type_id
                    JOIN Wasaeq.DELIVERY_SPEED_TIER t ON t.tier_id = r.tier_id
                    LEFT JOIN Wasaeq.GOV_AGENCY a ON a.agency_id = r.agency_id
                    LEFT JOIN Wasaeq.[USER] cu ON cu.user_id = r.courier_user_id
                    WHERE r.client_user_id = @c AND r.request_no = @n",
                    Database.P("@c", TestUser.ClientId),          // a client can only track their own requests
                    Database.P("@n", requestNo));

                if (req.Rows.Count == 0)
                {
                    Notice = $"No request {ClientRequests.Code(TestUser.ClientId, requestNo.Value)} was found in your account.";
                    LoadActive();
                    return;
                }

                var r = req.Rows[0];
                Found = true;
                No = requestNo;
                Code = ClientRequests.Code(TestUser.ClientId, requestNo.Value);
                Search = Code;
                Status = r["current_status"].ToString() ?? "";
                DocumentName = r["doc_name"].ToString() ?? "";
                AgencyName = r["agency_name"] as string ?? "—";
                Address = $"{r["delivery_street"]}, {r["delivery_district"]}, {r["delivery_city"]}";
                TierName = r["tier_name"].ToString() ?? "";
                Total = Convert.ToDecimal(r["total_amount"]);
                CreatedAt = Convert.ToDateTime(r["created_at"]);
                ExpectedAt = Convert.ToDateTime(r["expected_at"]);
                if (r["courier_name"] is string courier) CourierName = courier;
                CanChange = ClientRequests.CanChange(Status, r["courier_user_id"]);

                // Full status history, with who made each change and their role
                History = Database.Query(@"
                    SELECT l.log_no, l.status_value, l.logged_at, l.notes, u.full_name,
                           CASE WHEN EXISTS (SELECT 1 FROM Wasaeq.ADMIN x WHERE x.user_id = u.user_id) THEN 'Admin'
                                WHEN EXISTS (SELECT 1 FROM Wasaeq.COURIER x WHERE x.user_id = u.user_id) THEN 'Courier'
                                ELSE 'Client' END AS role
                    FROM Wasaeq.STATUS_LOG l
                    LEFT JOIN Wasaeq.[USER] u ON u.user_id = l.logged_by_user_id
                    WHERE l.client_user_id = @c AND l.request_no = @n
                    ORDER BY l.log_no",
                    Database.P("@c", TestUser.ClientId), Database.P("@n", requestNo));

                Files = Database.Query(@"
                    SELECT t.attachment_no, q.description AS requirement, t.file_type, t.verification_status
                    FROM Wasaeq.ATTACHMENT t
                    JOIN Wasaeq.DOCUMENT_REQUIREMENT q ON q.doc_type_id = t.doc_type_id AND q.requirement_no = t.requirement_no
                    WHERE t.client_user_id = @c AND t.request_no = @n
                    ORDER BY t.attachment_no",
                    Database.P("@c", TestUser.ClientId), Database.P("@n", requestNo));
            }
            catch (Exception ex)
            {
                Notice = "Could not load the request from the database: " + ex.Message;
            }
        }

        private void LoadActive()
        {
            Active = Database.Query(@"
                SELECT r.request_no, r.current_status, d.name AS doc_name
                FROM Wasaeq.SERVICE_REQUEST r
                JOIN Wasaeq.DOCUMENT_TYPE d ON d.doc_type_id = r.doc_type_id
                WHERE r.client_user_id = @c AND r.current_status NOT IN ('Delivered', 'Cancelled')
                ORDER BY r.created_at DESC",
                Database.P("@c", TestUser.ClientId));
        }
    }
}
