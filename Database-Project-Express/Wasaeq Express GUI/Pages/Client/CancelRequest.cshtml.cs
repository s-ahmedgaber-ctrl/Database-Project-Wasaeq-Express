using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using Wasaeq_Express_GUI.Data;

namespace Wasaeq_Express_GUI.Pages.Client
{
    /// <summary>
    /// Cancel a request before courier dispatch. Sets the status to 'Cancelled' and adds a STATUS_LOG entry
    /// "Cancelled by the client. Reason: ..." (the same format as the sample data). The schema has no
    /// cancel-reason column, so the reason is kept in STATUS_LOG.notes.
    /// </summary>
    public class CancelRequestModel : PageModel
    {
        public static readonly string[] Reasons =
            { "No longer needed", "Changed plans", "Incorrect request", "Will get it from the agency myself", "Other" };

        [BindProperty(SupportsGet = true)] public int? No { get; set; }
        [BindProperty] public string? Reason { get; set; }
        [BindProperty] public bool Acknowledge { get; set; }
        [BindProperty(SupportsGet = true)] public string? ReturnUrl { get; set; }

        public string? Notice { get; private set; }
        public bool Found { get; private set; }
        public bool CanChange { get; private set; }
        public string Code { get; private set; } = "";
        public string DocumentName { get; private set; } = "";
        public string Status { get; private set; } = "";
        public decimal AmountPaid { get; private set; }

        public void OnGet()
        {
            ReturnUrl = ReturnTo.Get(ReturnUrl, "/Client/MyRequests", "/Client/CancelRequest");
            if (Load() && !CanChange) Notice = ClientRequests.LockedReason(Status);
        }

        public IActionResult OnPost()
        {
            ReturnUrl = ReturnTo.Get(ReturnUrl, "/Client/MyRequests", "/Client/CancelRequest");
            if (!Load()) return Page();
            if (!CanChange)
            {
                Notice = ClientRequests.LockedReason(Status);
                return Page();
            }
            if (string.IsNullOrEmpty(Reason) || !Reasons.Contains(Reason))
            {
                Notice = "Choose a reason for cancellation.";
                return Page();
            }
            if (!Acknowledge)
            {
                Notice = "Tick the box to confirm you understand the refund conditions.";
                return Page();
            }

            try
            {
                Database.Transaction((con, tx) =>
                {
                    // Only while still Submitted with no courier (checked again here, in the same statement)
                    using (var cmd = new SqlCommand(@"
                        UPDATE Wasaeq.SERVICE_REQUEST
                        SET current_status = 'Cancelled'
                        WHERE client_user_id = @c AND request_no = @n
                          AND current_status = 'Submitted' AND courier_user_id IS NULL", con, tx))
                    {
                        cmd.Parameters.AddWithValue("@c", TestUser.ClientId);
                        cmd.Parameters.AddWithValue("@n", No);
                        if (cmd.ExecuteNonQuery() == 0)
                            throw new InvalidOperationException("A courier was just assigned, so this request can no longer be cancelled.");
                    }

                    // Next entry in the status history
                    using (var cmd = new SqlCommand(@"
                        INSERT INTO Wasaeq.STATUS_LOG
                            (client_user_id, request_no, log_no, status_value, logged_at, notes, logged_by_user_id)
                        SELECT @c, @n, ISNULL(MAX(log_no), 0) + 1, 'Cancelled', GETDATE(), @notes, @c
                        FROM Wasaeq.STATUS_LOG
                        WHERE client_user_id = @c AND request_no = @n", con, tx))
                    {
                        cmd.Parameters.AddWithValue("@c", TestUser.ClientId);
                        cmd.Parameters.AddWithValue("@n", No);
                        cmd.Parameters.AddWithValue("@notes", "Cancelled by the client. Reason: " + Reason);
                        cmd.ExecuteNonQuery();
                    }
                });

                TempData["Message"] = $"Request {Code} was cancelled." +
                    (AmountPaid > 0 ? $" Your refund of {AmountPaid:0.00} EGP will be handled under Payments & Receipts." : "");
                return LocalRedirect(ReturnUrl);
            }
            catch (Exception ex)
            {
                Notice = "The request was not cancelled: " + ex.Message;
                return Page();
            }
        }

        private bool Load()
        {
            try
            {
                if (No == null)
                {
                    Notice = "No request selected. Open one from My Requests.";
                    return false;
                }

                var req = Database.Query(@"
                    SELECT r.current_status, r.courier_user_id, d.name AS doc_name,
                           (SELECT ISNULL(SUM(p.amount), 0) FROM Wasaeq.PAYMENT_TRANSACTION p
                            WHERE p.client_user_id = r.client_user_id AND p.request_no = r.request_no
                              AND p.payment_status = 'Success') AS paid
                    FROM Wasaeq.SERVICE_REQUEST r
                    JOIN Wasaeq.DOCUMENT_TYPE d ON d.doc_type_id = r.doc_type_id
                    WHERE r.client_user_id = @c AND r.request_no = @n",
                    Database.P("@c", TestUser.ClientId), Database.P("@n", No));
                if (req.Rows.Count == 0)
                {
                    Notice = "That request was not found in your account.";
                    return false;
                }

                var r = req.Rows[0];
                Found = true;
                Code = ClientRequests.Code(TestUser.ClientId, No.Value);
                Status = r["current_status"].ToString() ?? "";
                DocumentName = r["doc_name"].ToString() ?? "";
                CanChange = ClientRequests.CanChange(Status, r["courier_user_id"]);
                AmountPaid = Convert.ToDecimal(r["paid"]);
                return true;
            }
            catch (Exception ex)
            {
                Notice = "Could not load the request from the database: " + ex.Message;
                return false;
            }
        }
    }
}
