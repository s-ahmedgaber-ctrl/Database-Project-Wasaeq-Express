
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using System.Data;

namespace Wasaeq_Express_GUI.Pages.Admin
{
    public class IndexModel : PageModel
    {
        public int ActiveCouriers { get; private set; }
        public int TotalRequests { get; private set; }
        public decimal TodayIncome { get; private set; }
        public int PendingRequests { get; private set; }
        public int CompletedRequests { get; private set; }
        public int PendingApprovals { get; private set; }

        public void OnGet()
        {
            // Database connection string
            string con = @"Data Source=localhost;Initial Catalog=WasaeqExpress;Integrated Security=True;Trust Server Certificate=True";

            
            SqlConnection con2 = new SqlConnection(con);

            
            string Query = @"
    SELECT
        (SELECT COUNT(*)
         FROM Wasaeq.COURIER C, Wasaeq.[USER] U
         WHERE C.user_id = U.user_id
         AND C.duty_status = 'Online'
         AND U.account_status = 'Active')
         AS active_couriers,

        (SELECT COUNT(*)
         FROM Wasaeq.SERVICE_REQUEST)
         AS total_requests,

        (SELECT SUM(amount)
         FROM Wasaeq.PAYMENT_TRANSACTION
         WHERE payment_status = 'Success'
         AND CAST(paid_at AS DATE) = CAST(GETDATE() AS DATE))
         AS todays_income,

        (SELECT COUNT(*)
         FROM Wasaeq.SERVICE_REQUEST
         WHERE current_status = 'Submitted')
         AS pending_requests,

        (SELECT COUNT(*)
         FROM Wasaeq.SERVICE_REQUEST
         WHERE current_status = 'Delivered')
         AS completed_requests,

        (SELECT COUNT(*)
         FROM Wasaeq.[USER]
         WHERE account_status = 'Pending')
         AS pending_approvals;";

            try
            {
                // Open the database connection
                con2.Open();

                // Create the SQL command
                SqlCommand cmd = new SqlCommand(Query, con2);

                // Store the query results
                DataTable dt = new DataTable();

                dt.Load(cmd.ExecuteReader());

                // Read the returned data
                foreach (DataRow row in dt.Rows)
                {
                    ActiveCouriers =
                        Convert.ToInt32(row["active_couriers"]);

                    TotalRequests =
                        Convert.ToInt32(row["total_requests"]);

                    TodayIncome =
                        row["todays_income"] == DBNull.Value
                        ? 0
                        : Convert.ToDecimal(row["todays_income"]);

                    PendingRequests =
                        Convert.ToInt32(row["pending_requests"]);

                    CompletedRequests =
                        Convert.ToInt32(row["completed_requests"]);

                    PendingApprovals =
                        Convert.ToInt32(row["pending_approvals"]);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
                throw;
            }
            finally
            {
                // Close the database connection
                con2.Close();
            }
        }
    }
}
