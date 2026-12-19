using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using System.Data;

namespace Wasaeq_Express_GUI.Pages.Admin
{
    public class User_ManagementModel : PageModel
    {
        private const string con = @"Data Source=localhost;Initial Catalog=WasaeqExpress;Integrated Security=True;Trust Server Certificate=True";
        [BindProperty(SupportsGet = true)] public string? Search { get; set; }
        [BindProperty(SupportsGet = true)] public string? Role { get; set; }
        [BindProperty(SupportsGet = true)] public string? Verification { get; set; }
        [BindProperty(SupportsGet = true)] public int? SelectedId { get; set; }
        public DataTable UsersTable { get; } = new DataTable();
        public DataRow? SelectedUser { get; private set; }
        public string? Notice { get; private set; }

        public void OnGet()
        {
            using SqlConnection con2 = new SqlConnection(con);
            string Query = @"SELECT U.user_id,U.full_name,U.email,U.phone,U.account_status,
                U.created_at,U.approved_at,A.full_name AS approved_by,C.national_id,CR.vehicle_type,
                CASE WHEN C.user_id IS NOT NULL THEN 'Client' ELSE 'Courier' END AS role_name
                FROM Wasaeq.[USER] U
                LEFT JOIN Wasaeq.CLIENT C ON C.user_id=U.user_id
                LEFT JOIN Wasaeq.COURIER CR ON CR.user_id=U.user_id
                LEFT JOIN Wasaeq.[USER] A ON A.user_id=U.approved_by_admin_id
                WHERE (C.user_id IS NOT NULL OR CR.user_id IS NOT NULL)
                AND NOT EXISTS (SELECT 1 FROM Wasaeq.ADMIN WHERE user_id=U.user_id)";
            try
            {
                con2.Open();
                SqlCommand cmd = new SqlCommand(Query + @" AND (@search='' OR U.full_name LIKE @pattern OR U.email LIKE @pattern)
                    AND (@role='' OR (@role='Client' AND C.user_id IS NOT NULL) OR (@role='Courier' AND CR.user_id IS NOT NULL))
                    AND (@status='' OR U.account_status=@status OR (@status='Verified' AND U.account_status IN ('Active','Suspended')))
                    ORDER BY U.user_id", con2);
                cmd.Parameters.AddWithValue("@search", Search ?? "");
                cmd.Parameters.AddWithValue("@pattern", "%" + (Search ?? "") + "%");
                cmd.Parameters.AddWithValue("@role", Role ?? "");
                cmd.Parameters.AddWithValue("@status", Verification ?? "");
                UsersTable.Clear();
                UsersTable.Load(cmd.ExecuteReader());
                if (SelectedId.HasValue)
                {
                    SqlCommand selected = new SqlCommand(Query + " AND U.user_id=@id", con2);
                    selected.Parameters.AddWithValue("@id", SelectedId.Value);
                    DataTable dt = new DataTable();
                    dt.Load(selected.ExecuteReader());
                    if (dt.Rows.Count > 0) SelectedUser = dt.Rows[0];
                }
            }
            finally { con2.Close(); }
        }

        public IActionResult OnPost(string operation)
        {
            if (!SelectedId.HasValue) return RedirectToPage();
            string oldStatus, newStatus;
            switch (operation)
            {
                case "Approve": oldStatus = "Pending"; newStatus = "Active"; break;
                case "Reject": oldStatus = "Pending"; newStatus = "Rejected"; break;
                case "Suspend": oldStatus = "Active"; newStatus = "Suspended"; break;
                case "Reactivate": oldStatus = "Suspended"; newStatus = "Active"; break;
                default: return RedirectToPage();
            }
            using SqlConnection con2 = new SqlConnection(con);
            // Approval administrator ID must be supplied by the authenticated session during integration.
            string Query = @"UPDATE Wasaeq.[USER] SET account_status=@new,
                approved_at=CASE WHEN @operation='Approve' THEN GETDATE() ELSE approved_at END
                WHERE user_id=@id AND account_status=@old
                AND NOT EXISTS (SELECT 1 FROM Wasaeq.ADMIN WHERE user_id=@id)
                AND (EXISTS (SELECT 1 FROM Wasaeq.CLIENT WHERE user_id=@id)
                OR EXISTS (SELECT 1 FROM Wasaeq.COURIER WHERE user_id=@id))";
            try
            {
                con2.Open();
                SqlCommand cmd = new SqlCommand(Query, con2);
                cmd.Parameters.AddWithValue("@id", SelectedId.Value);
                cmd.Parameters.AddWithValue("@old", oldStatus);
                cmd.Parameters.AddWithValue("@new", newStatus);
                cmd.Parameters.AddWithValue("@operation", operation);
                if (cmd.ExecuteNonQuery() == 0) Notice = "Account not found or status has changed.";
            }
            catch (SqlException ex) { Console.WriteLine(ex.Message); Notice = "Unable to update account."; }
            finally { con2.Close(); }
            if (Notice != null) { OnGet(); return Page(); }
            return RedirectToPage(new { Search, Role, Verification, SelectedId });
        }
    }
}
