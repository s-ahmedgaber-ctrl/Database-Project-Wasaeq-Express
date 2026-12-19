using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using System.Data;

namespace Wasaeq_Express_GUI.Pages.Admin
{
    public class TicketsModel : PageModel
    {
        private const string con = @"Data Source=localhost;Initial Catalog=WasaeqExpress;Integrated Security=True;Trust Server Certificate=True";
        [BindProperty(SupportsGet = true)] public string? Search { get; set; }
        [BindProperty(SupportsGet = true)] public string? Category { get; set; }
        [BindProperty(SupportsGet = true)] public string? Status { get; set; }
        [BindProperty(SupportsGet = true)] public int? Id { get; set; }
        [BindProperty] public string? Note { get; set; }
        [BindProperty] public string? Decision { get; set; }
        public string? Notice { get; private set; }
        public DataTable TicketsTable { get; } = new DataTable();
        public DataTable SelectedTable { get; } = new DataTable();
        public DataTable CategoriesTable { get; } = new DataTable();
        public DataTable StatusesTable { get; } = new DataTable();

        public void OnGet()
        {
            using SqlConnection con2 = new SqlConnection(con);
            try
            {
                con2.Open();
                string query = @"SELECT T.*, U.full_name, R.total_amount, R.current_status
                    FROM Wasaeq.SUPPORT_TICKET T
                    JOIN Wasaeq.[USER] U ON U.user_id=T.client_user_id
                    LEFT JOIN Wasaeq.SERVICE_REQUEST R ON R.client_user_id=T.request_client_user_id AND R.request_no=T.request_no";
                SqlCommand cmd = new SqlCommand(query + @" WHERE
                    (@search='' OR U.full_name LIKE @pattern OR T.subject LIKE @pattern
                    OR CAST(T.ticket_id AS varchar(20))=@search OR CAST(T.request_no AS varchar(20))=@search)
                    AND (@category='' OR T.ticket_type=@category)
                    AND (@status='' OR T.status=@status) ORDER BY T.created_at DESC", con2);
                cmd.Parameters.AddWithValue("@search", Search?.Trim() ?? "");
                cmd.Parameters.AddWithValue("@pattern", "%" + (Search?.Trim() ?? "") + "%");
                cmd.Parameters.AddWithValue("@category", Category ?? "");
                cmd.Parameters.AddWithValue("@status", Status ?? "");
                TicketsTable.Load(cmd.ExecuteReader());
                CategoriesTable.Load(new SqlCommand("SELECT DISTINCT ticket_type FROM Wasaeq.SUPPORT_TICKET ORDER BY ticket_type", con2).ExecuteReader());
                StatusesTable.Load(new SqlCommand("SELECT DISTINCT status FROM Wasaeq.SUPPORT_TICKET ORDER BY status", con2).ExecuteReader());
                if (Id.HasValue)
                {
                    SqlCommand selected = new SqlCommand(query + " WHERE T.ticket_id=@id", con2);
                    selected.Parameters.AddWithValue("@id", Id.Value);
                    SelectedTable.Load(selected.ExecuteReader());
                    if (SelectedTable.Rows.Count > 0)
                    {
                        Note ??= SelectedTable.Rows[0]["resolution_note"].ToString();
                    }
                }
            }
            catch (SqlException ex)
            {
                Console.WriteLine(ex.Message);
                Notice = "Unable to load tickets.";
            }
            finally { con2.Close(); }
        }

        public IActionResult OnPost()
        {
            // Temporary development administrator; replace with authenticated ID.
            const int adminId = 41;
            if (!ModelState.IsValid || !Id.HasValue || string.IsNullOrWhiteSpace(Note) ||
                (Decision != "In review" && Decision != "Resolved" &&
                 Decision != "Refund approved" && Decision != "Refund rejected"))
            {
                OnGet();
                Notice = "Select a ticket, enter a note and choose a valid decision.";
                return Page();
            }
            using SqlConnection con2 = new SqlConnection(con);
            try
            {
                con2.Open();
                using SqlTransaction transaction = con2.BeginTransaction(IsolationLevel.Serializable);
                try
                {
                    // Lock the ticket and check its current state.
                    SqlCommand read = new SqlCommand(@"SELECT ticket_type,status,client_user_id,request_client_user_id,request_no
                        FROM Wasaeq.SUPPORT_TICKET WITH (UPDLOCK,HOLDLOCK) WHERE ticket_id=@id", con2, transaction);
                    read.Parameters.AddWithValue("@id", Id.Value);
                    DataTable dt = new DataTable();
                    dt.Load(read.ExecuteReader());
                    if (dt.Rows.Count != 1) throw new InvalidOperationException("Ticket not found.");
                    DataRow row = dt.Rows[0];
                    string status = row["status"].ToString() ?? "";
                    if (status != "Open" && status != "In review")
                        throw new InvalidOperationException("Only open or in-review tickets can be changed.");
                    bool refund = Decision == "Refund approved" || Decision == "Refund rejected";
                    if (refund && !string.Equals(row["ticket_type"].ToString(), "Refund request", StringComparison.OrdinalIgnoreCase))
                        throw new InvalidOperationException("This is not a refund request.");
                    if (Decision == "Refund approved")
                    {
                        if (row.IsNull("request_client_user_id") || row.IsNull("request_no") ||
                            Convert.ToInt32(row["request_client_user_id"]) != Convert.ToInt32(row["client_user_id"]))
                            throw new InvalidOperationException("A refund requires the client's own related request.");
                        // Simulate a full refund only when exactly one successful full payment exists.
                        SqlCommand payment = new SqlCommand(@"UPDATE P SET payment_status='Refunded'
                            FROM Wasaeq.PAYMENT_TRANSACTION P
                            JOIN Wasaeq.SERVICE_REQUEST R ON R.client_user_id=P.client_user_id AND R.request_no=P.request_no
                            WHERE P.client_user_id=@client AND P.request_no=@request
                            AND P.payment_status='Success' AND P.amount=R.total_amount
                            AND (SELECT COUNT(*) FROM Wasaeq.PAYMENT_TRANSACTION X
                                 WHERE X.client_user_id=P.client_user_id AND X.request_no=P.request_no
                                 AND X.payment_status IN ('Success','Refunded'))=1", con2, transaction);
                        payment.Parameters.AddWithValue("@client", row["request_client_user_id"]);
                        payment.Parameters.AddWithValue("@request", row["request_no"]);
                        if (payment.ExecuteNonQuery() != 1)
                            throw new InvalidOperationException("No unique successful full payment is available for refund.");
                    }
                    SqlCommand save = new SqlCommand(@"UPDATE Wasaeq.SUPPORT_TICKET
                        SET status=@status,resolution_note=@note,
                        resolved_at=CASE WHEN @status='In review' THEN NULL ELSE GETDATE() END,
                        resolved_by_admin_id=CASE WHEN @status='In review' THEN NULL ELSE @admin END
                        WHERE ticket_id=@id", con2, transaction);
                    save.Parameters.AddWithValue("@status", Decision);
                    save.Parameters.AddWithValue("@note", Note.Trim());
                    save.Parameters.AddWithValue("@admin", adminId);
                    save.Parameters.AddWithValue("@id", Id.Value);
                    if (save.ExecuteNonQuery() != 1) throw new InvalidOperationException("Ticket not found.");
                    transaction.Commit();
                }
                catch { transaction.Rollback(); throw; }
            }
            catch (Exception ex) when (ex is SqlException || ex is InvalidOperationException)
            {
                Console.WriteLine(ex.Message);
                OnGet();
                Notice = ex is InvalidOperationException ? ex.Message : "Unable to save the resolution. Check database values.";
                return Page();
            }
            finally { con2.Close(); }
            return RedirectToPage(new { Id, Search, Category, Status });
        }
    }
}
