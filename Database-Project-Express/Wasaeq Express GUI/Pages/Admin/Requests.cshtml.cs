using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using System.Data;

namespace Wasaeq_Express_GUI.Pages.Admin
{
    public class RequestsModel : PageModel
    {
        private const string con = @"Data Source=localhost;Initial Catalog=WasaeqExpress;Integrated Security=True;Trust Server Certificate=True";
        [BindProperty(SupportsGet = true)] public string? Search { get; set; }
        [BindProperty(SupportsGet = true)] public string? Status { get; set; }
        [BindProperty(SupportsGet = true)] public string? Zone { get; set; }
        [BindProperty(SupportsGet = true)] public int? ClientId { get; set; }
        [BindProperty(SupportsGet = true)] public int? RequestNo { get; set; }
        [BindProperty] public int? CourierId { get; set; }
        [BindProperty] public string? Notes { get; set; }
        [TempData] public string? Notice { get; set; }
        public DataTable RequestsTable { get; } = new DataTable();
        public DataTable ZonesTable { get; } = new DataTable();
        public DataTable StatusTable { get; } = new DataTable();
        public DataTable CouriersTable { get; } = new DataTable();
        public DataTable HistoryTable { get; } = new DataTable();
        public DataTable SelectedTable { get; } = new DataTable();

        // Shared eligibility conditions for display and dispatch validation.
        private const string Eligible = @" C.duty_status='Online' AND U.account_status='Active'
            AND EXISTS (SELECT 1 FROM Wasaeq.COURIER_ZONE CZ JOIN Wasaeq.SERVICE_ZONE Z ON Z.zone_id=CZ.zone_id
                JOIN Wasaeq.SERVICE_ZONE_DISTRICT SD ON SD.zone_id=Z.zone_id
                WHERE CZ.courier_user_id=C.user_id AND Z.city=R.delivery_city AND SD.district=R.delivery_district)
            AND NOT EXISTS (SELECT 1 FROM Wasaeq.SERVICE_REQUEST B WHERE B.courier_user_id=C.user_id
                AND (B.client_user_id<>R.client_user_id OR B.request_no<>R.request_no)
                AND (B.current_status IS NULL OR B.current_status NOT IN ('Delivered','Cancelled','Rejected','Refunded')))
            AND NOT EXISTS (SELECT 1 FROM Wasaeq.LEGAL_DELEGATION L WHERE L.client_user_id=R.client_user_id
                AND L.request_no=R.request_no AND L.courier_user_id<>C.user_id)";
        private const string Dispatchable = @" R.current_status IN ('Submitted','Courier Assigned')
            AND EXISTS (SELECT 1 FROM Wasaeq.PAYMENT_TRANSACTION P WHERE P.client_user_id=R.client_user_id
                AND P.request_no=R.request_no AND P.payment_status='Success' AND P.amount=R.total_amount)
            AND EXISTS (SELECT 1 FROM Wasaeq.AGENCY_DOCUMENT_TYPE A WHERE A.agency_id=R.agency_id AND A.doc_type_id=R.doc_type_id)";

        public void OnGet()
        {
            using SqlConnection con2 = new SqlConnection(con);
            try
            {
                con2.Open();
                SqlCommand cmd = new SqlCommand(@"SELECT R.client_user_id,R.request_no,U.full_name,D.name AS document_name,
                    A.agency_name,CU.full_name AS courier_name,R.current_status
                    FROM Wasaeq.SERVICE_REQUEST R JOIN Wasaeq.[USER] U ON U.user_id=R.client_user_id
                    JOIN Wasaeq.DOCUMENT_TYPE D ON D.doc_type_id=R.doc_type_id
                    LEFT JOIN Wasaeq.GOV_AGENCY A ON A.agency_id=R.agency_id
                    LEFT JOIN Wasaeq.[USER] CU ON CU.user_id=R.courier_user_id
                    WHERE (@search='' OR U.full_name LIKE @pattern OR D.name LIKE @pattern
                    OR CONVERT(varchar(20),R.request_no) LIKE @pattern
                    OR CONCAT(R.client_user_id,'-',R.request_no) LIKE @pattern)
                    AND (@status='' OR R.current_status=@status)
                    AND (@zone='' OR EXISTS (SELECT 1 FROM Wasaeq.SERVICE_ZONE Z JOIN Wasaeq.SERVICE_ZONE_DISTRICT SD ON SD.zone_id=Z.zone_id
                    WHERE CONVERT(varchar(20),Z.zone_id)=@zone AND Z.city=R.delivery_city AND SD.district=R.delivery_district))
                    ORDER BY R.created_at DESC,R.client_user_id,R.request_no", con2);
                cmd.Parameters.AddWithValue("@search", Search ?? "");
                cmd.Parameters.AddWithValue("@pattern", "%" + (Search ?? "") + "%");
                cmd.Parameters.AddWithValue("@status", Status ?? "");
                cmd.Parameters.AddWithValue("@zone", Zone ?? "");
                RequestsTable.Load(cmd.ExecuteReader());
                ZonesTable.Load(new SqlCommand("SELECT zone_id,zone_name,city FROM Wasaeq.SERVICE_ZONE ORDER BY zone_name",con2).ExecuteReader());
                StatusTable.Load(new SqlCommand("SELECT DISTINCT current_status FROM Wasaeq.SERVICE_REQUEST WHERE current_status IS NOT NULL ORDER BY current_status",con2).ExecuteReader());
                if (!ClientId.HasValue || !RequestNo.HasValue) return;
                SqlCommand selected = new SqlCommand(@"SELECT R.*, CASE WHEN " + Dispatchable + @" THEN 1 ELSE 0 END AS can_dispatch
                    FROM Wasaeq.SERVICE_REQUEST R WHERE R.client_user_id=@client AND R.request_no=@request",con2);
                selected.Parameters.AddWithValue("@client",ClientId.Value);
                selected.Parameters.AddWithValue("@request",RequestNo.Value);
                SelectedTable.Load(selected.ExecuteReader());
                if (SelectedTable.Rows.Count==0) return;
                SqlCommand couriers = new SqlCommand(@"SELECT C.user_id,U.full_name FROM Wasaeq.COURIER C JOIN Wasaeq.[USER] U ON U.user_id=C.user_id
                    CROSS JOIN Wasaeq.SERVICE_REQUEST R WHERE R.client_user_id=@client AND R.request_no=@request AND " + Dispatchable + " AND " + Eligible + " ORDER BY U.full_name",con2);
                couriers.Parameters.AddWithValue("@client",ClientId.Value);
                couriers.Parameters.AddWithValue("@request",RequestNo.Value);
                CouriersTable.Load(couriers.ExecuteReader());
                SqlCommand history = new SqlCommand(@"SELECT L.status_value,L.logged_at,L.notes,U.full_name FROM Wasaeq.STATUS_LOG L
                    LEFT JOIN Wasaeq.[USER] U ON U.user_id=L.logged_by_user_id WHERE L.client_user_id=@client AND L.request_no=@request ORDER BY L.log_no DESC",con2);
                history.Parameters.AddWithValue("@client",ClientId.Value);
                history.Parameters.AddWithValue("@request",RequestNo.Value);
                HistoryTable.Load(history.ExecuteReader());
            }
            catch (SqlException ex) { Console.WriteLine(ex.Message); Notice="Unable to load requests."; }
            finally { con2.Close(); }
        }

        public IActionResult OnPost()
        {
            if (!ModelState.IsValid || ClientId.GetValueOrDefault()<=0 || RequestNo.GetValueOrDefault()<=0 || CourierId.GetValueOrDefault()<=0 || (Notes?.Length ?? 0)>400)
            { Notice="Select a valid request and courier. Notes must not exceed 400 characters."; return RedirectToPage(new { Search,Status,Zone,ClientId,RequestNo }); }
            // Temporary local demo administrator. Replace with authenticated admin ID before integration.
            const int adminId=41;
            using SqlConnection con2 = new SqlConnection(con);
            try
            {
                con2.Open();
                using SqlTransaction transaction=con2.BeginTransaction(IsolationLevel.Serializable);
                try
                {
                    // Recheck every constraint at save time, not just when displaying the dropdown.
                    SqlCommand cmd=new SqlCommand(@"UPDATE R SET courier_user_id=@courier, dispatched_by_admin_id=@admin,
                        assigned_at=GETDATE(), current_status='Courier Assigned'
                        FROM Wasaeq.SERVICE_REQUEST R WHERE R.client_user_id=@client AND R.request_no=@request
                        AND " + Dispatchable + @" AND EXISTS (SELECT 1 FROM Wasaeq.ADMIN A JOIN Wasaeq.[USER] AU ON AU.user_id=A.user_id WHERE A.user_id=@admin AND AU.account_status='Active')
                        AND EXISTS (SELECT 1 FROM Wasaeq.COURIER C JOIN Wasaeq.[USER] U ON U.user_id=C.user_id WHERE C.user_id=@courier AND " + Eligible + ")",con2,transaction);
                    cmd.Parameters.AddWithValue("@client",ClientId.Value);
                    cmd.Parameters.AddWithValue("@request",RequestNo.Value);
                    cmd.Parameters.AddWithValue("@courier",CourierId.Value);
                    cmd.Parameters.AddWithValue("@admin",adminId);
                    if (cmd.ExecuteNonQuery()!=1) throw new InvalidOperationException("Request or courier is no longer eligible.");
                    SqlCommand log=new SqlCommand(@"INSERT INTO Wasaeq.STATUS_LOG(client_user_id,request_no,log_no,status_value,logged_at,notes,logged_by_user_id)
                        SELECT @client,@request,ISNULL(MAX(log_no),0)+1,'Courier Assigned',GETDATE(),@notes,@admin
                        FROM Wasaeq.STATUS_LOG WITH (UPDLOCK,HOLDLOCK) WHERE client_user_id=@client AND request_no=@request",con2,transaction);
                    log.Parameters.AddWithValue("@client",ClientId.Value);
                    log.Parameters.AddWithValue("@request",RequestNo.Value);
                    log.Parameters.AddWithValue("@admin",adminId);
                    log.Parameters.AddWithValue("@notes", "Admin assigned courier " + CourierId.Value + ". " + (Notes ?? ""));
                    log.ExecuteNonQuery();
                    transaction.Commit();
                    Notice="Courier assignment saved.";
                }
                catch { transaction.Rollback(); throw; }
            }
            catch (Exception ex) when (ex is SqlException || ex is InvalidOperationException)
            { Console.WriteLine(ex.Message); Notice="Assignment failed. Check payment, request status, agency, courier availability and administrator account."; }
            finally { con2.Close(); }
            return RedirectToPage(new { Search,Status,Zone,ClientId,RequestNo });
        }
    }
}
