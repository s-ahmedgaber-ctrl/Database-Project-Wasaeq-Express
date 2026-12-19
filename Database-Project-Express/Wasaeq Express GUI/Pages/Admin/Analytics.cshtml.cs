using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using System.Data;
using System;
using System.Text;
using System.Globalization;

namespace Wasaeq_Express_GUI.Pages.Admin
{
    public class AnalyticsModel : PageModel
    {
        private const string con = @"Data Source=localhost;Initial Catalog=WasaeqExpress;Integrated Security=True;Trust Server Certificate=True";

        [BindProperty(SupportsGet = true)]
        public DateTime? Start { get; set; }
        [BindProperty(SupportsGet = true)]
        public DateTime? End { get; set; }
        [BindProperty(SupportsGet = true)]
        public string? Zone { get; set; }

        public decimal TotalRevenue { get; private set; }
        public string AverageProcessing { get; private set; } = "N/A";
        public int CompletedRequests { get; private set; }
        public int RefundRequests { get; private set; }
        public string? Notice { get; private set; }
        public DataTable ZonesTable { get; } = new DataTable();
        public DataTable DocumentsTable { get; } = new DataTable();
        public DataTable HoursTable { get; } = new DataTable();

        // Zone is determined by the request's delivery city and district.
        private const string ZoneFilter = @"(@zone IS NULL OR EXISTS (
            SELECT 1 FROM Wasaeq.SERVICE_ZONE Z
            JOIN Wasaeq.SERVICE_ZONE_DISTRICT D ON D.zone_id = Z.zone_id
            WHERE Z.zone_id = @zone AND Z.city = R.delivery_city
            AND D.district = R.delivery_district))";

        public void OnGet()
        {
            LoadReport();
        }

        private bool LoadReport()
        {
            using SqlConnection con2 = new SqlConnection(con);
            try
            {
                con2.Open();
                SqlCommand zones = new SqlCommand(
                    "SELECT zone_id, zone_name, city FROM Wasaeq.SERVICE_ZONE ORDER BY zone_name", con2);
                ZonesTable.Load(zones.ExecuteReader());

                if (!ValidateDates()) return false;
                int zoneId = 0;
                if (!string.IsNullOrWhiteSpace(Zone))
                {
                    if (!int.TryParse(Zone, out zoneId) || zoneId <= 0)
                    {
                        Notice = "Invalid zone.";
                        return false;
                    }
                    bool found = false;
                    foreach (DataRow row in ZonesTable.Rows)
                        if (Convert.ToInt32(row["zone_id"]) == zoneId) found = true;
                    if (!found) { Notice = "Zone not found."; return false; }
                }

                // Each metric uses the date of its own event.
                string Query = @"
                    SELECT
                    (SELECT ISNULL(SUM(P.amount), 0)
                     FROM Wasaeq.PAYMENT_TRANSACTION P
                     JOIN Wasaeq.SERVICE_REQUEST R ON R.client_user_id=P.client_user_id AND R.request_no=P.request_no
                     WHERE P.payment_status='Success'
                     AND (@start IS NULL OR P.paid_at >= @start)
                     AND (@end IS NULL OR P.paid_at < @end)
                     AND " + ZoneFilter + @") AS revenue,
                    (SELECT COUNT(*) FROM Wasaeq.SERVICE_REQUEST R
                     CROSS APPLY (SELECT MIN(L.logged_at) AS delivered_at
                         FROM Wasaeq.STATUS_LOG L WHERE L.client_user_id=R.client_user_id
                         AND L.request_no=R.request_no AND L.status_value='Delivered') X
                     WHERE R.current_status='Delivered' AND X.delivered_at IS NOT NULL
                     AND (@start IS NULL OR X.delivered_at >= @start)
                     AND (@end IS NULL OR X.delivered_at < @end)
                     AND " + ZoneFilter + @") AS completed,
                    (SELECT AVG(CAST(DATEDIFF_BIG(SECOND,R.created_at,X.delivered_at) AS float)/3600.0)
                     FROM Wasaeq.SERVICE_REQUEST R
                     CROSS APPLY (SELECT MIN(L.logged_at) AS delivered_at
                         FROM Wasaeq.STATUS_LOG L WHERE L.client_user_id=R.client_user_id
                         AND L.request_no=R.request_no AND L.status_value='Delivered') X
                     WHERE R.current_status='Delivered' AND X.delivered_at >= R.created_at
                     AND (@start IS NULL OR X.delivered_at >= @start)
                     AND (@end IS NULL OR X.delivered_at < @end)
                     AND " + ZoneFilter + @") AS average_hours,
                    (SELECT COUNT(*) FROM Wasaeq.SUPPORT_TICKET T
                     LEFT JOIN Wasaeq.SERVICE_REQUEST R ON R.client_user_id=T.request_client_user_id AND R.request_no=T.request_no
                     WHERE T.ticket_type='Refund request'
                     AND (@start IS NULL OR T.created_at >= @start)
                     AND (@end IS NULL OR T.created_at < @end)
                     AND " + ZoneFilter + @") AS refunds;";
                SqlCommand cmd = new SqlCommand(Query, con2);
                AddFilters(cmd, zoneId);
                DataTable metrics = new DataTable();
                metrics.Load(cmd.ExecuteReader());

                // Count requests by document and by creation hour.
                SqlCommand docs = new SqlCommand(@"SELECT TOP (10) D.name AS document, COUNT(*) AS requests
                    FROM Wasaeq.SERVICE_REQUEST R JOIN Wasaeq.DOCUMENT_TYPE D ON D.doc_type_id=R.doc_type_id
                    WHERE (@start IS NULL OR R.created_at >= @start)
                    AND (@end IS NULL OR R.created_at < @end) AND " + ZoneFilter + @"
                    GROUP BY D.doc_type_id,D.name ORDER BY requests DESC,D.name", con2);
                AddFilters(docs, zoneId);
                DocumentsTable.Load(docs.ExecuteReader());

                SqlCommand hours = new SqlCommand(@"SELECT DATEPART(HOUR,R.created_at) AS hour, COUNT(*) AS requests
                    FROM Wasaeq.SERVICE_REQUEST R
                    WHERE (@start IS NULL OR R.created_at >= @start)
                    AND (@end IS NULL OR R.created_at < @end) AND " + ZoneFilter + @"
                    GROUP BY DATEPART(HOUR,R.created_at) ORDER BY hour", con2);
                AddFilters(hours, zoneId);
                HoursTable.Load(hours.ExecuteReader());

                foreach (DataRow row in metrics.Rows)
                {
                    TotalRevenue = Convert.ToDecimal(row["revenue"]);
                    CompletedRequests = Convert.ToInt32(row["completed"]);
                    RefundRequests = Convert.ToInt32(row["refunds"]);
                    if (row["average_hours"] != DBNull.Value)
                        AverageProcessing = Convert.ToDouble(row["average_hours"]).ToString("0.00", CultureInfo.InvariantCulture) + " hours";
                }
                return true;
            }
            catch (SqlException ex)
            {
                Console.WriteLine(ex.Message);
                Notice = "Unable to load analytics from the database.";
                DocumentsTable.Clear();
                HoursTable.Clear();
                return false;
            }
            finally { con2.Close(); }
        }

        private bool ValidateDates()
        {
            if (!ModelState.IsValid ||
                (Start.HasValue && Start.Value.Date < new DateTime(1753,1,1)) ||
                (End.HasValue && (End.Value.Date < new DateTime(1753,1,1) || End.Value.Date == DateTime.MaxValue.Date)))
            {
                Notice = "Enter valid dates.";
                return false;
            }
            if (Start.HasValue && End.HasValue && Start.Value.Date > End.Value.Date)
            {
                Notice = "Start date must be before or equal to end date.";
                return false;
            }
            return true;
        }

        // Use the same parameters for every report query.
        private void AddFilters(SqlCommand cmd, int zoneId)
        {
            cmd.Parameters.Add("@start", SqlDbType.DateTime).Value =
                Start.HasValue ? (object)Start.Value.Date : DBNull.Value;
            cmd.Parameters.Add("@end", SqlDbType.DateTime).Value =
                End.HasValue ? (object)End.Value.Date.AddDays(1) : DBNull.Value;
            cmd.Parameters.Add("@zone", SqlDbType.Int).Value =
                zoneId > 0 ? (object)zoneId : DBNull.Value;
        }

        public IActionResult OnGetExport()
        {
            if (!LoadReport()) return Page();

            string zoneName = "All";
            foreach (DataRow row in ZonesTable.Rows)
                if (row["zone_id"].ToString() == Zone)
                    zoneName = row["zone_name"].ToString() + " - " + row["city"].ToString();

            var report = new StringBuilder();
            report.AppendLine("Wasaeq Express - analytics report");
            report.AppendLine("Start date," + (Start?.ToString("yyyy-MM-dd") ?? "All"));
            report.AppendLine("End date," + (End?.ToString("yyyy-MM-dd") ?? "All"));
            report.AppendLine("Zone," + Csv(zoneName));
            report.AppendLine("Metric,Value");
            report.AppendLine("Total revenue," + TotalRevenue.ToString("0.00", CultureInfo.InvariantCulture) + " EGP");
            report.AppendLine("Average processing," + Csv(AverageProcessing));
            report.AppendLine("Completed requests," + CompletedRequests);
            report.AppendLine("Refund requests," + RefundRequests);
            report.AppendLine();
            report.AppendLine("Document,Requests");
            foreach (DataRow row in DocumentsTable.Rows)
                report.AppendLine(Csv(row["document"].ToString() ?? "") + "," + row["requests"]);
            report.AppendLine();
            report.AppendLine("Hour,Requests");
            foreach (DataRow row in HoursTable.Rows)
                report.AppendLine(row["hour"] + "," + row["requests"]);

            return File(Encoding.UTF8.GetBytes("\uFEFF" + report.ToString()),
                "text/csv", "wasaeq-analytics-report.csv");
        }

        // Escape CSV text and prevent spreadsheet formula interpretation.
        private static string Csv(string value)
        {
            string trimmed = value.TrimStart();
            if (trimmed.Length > 0 && "=+-@".Contains(trimmed[0]))
                value = "'" + value;
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }
    }
}
