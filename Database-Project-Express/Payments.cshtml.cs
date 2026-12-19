using System.Data;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using WasaeqExpress.Data;

namespace Wasaeq_Express_GUI.Pages.Client
{
    public class PaymentsModel : PageModel
    {
        private readonly Database _db;

        public PaymentsModel(Database db)
        {
            _db = db;
        }

        public int ClientUserId { get; private set; } = 27;

        public decimal TotalPaid { get; private set; }

        public decimal Refunds { get; private set; }

        public string LastPayment { get; private set; } = "—";

        public List<PaymentRow> Transactions { get; private set; } = new();

        [BindProperty(SupportsGet = true)]
        public string? Search { get; set; }

        [BindProperty(SupportsGet = true)]
        public string? Status { get; set; }

        [BindProperty(SupportsGet = true)]
        public string? Method { get; set; }

        public string? Notice { get; private set; }

        public sealed class PaymentRow
        {
            public int TransactionId { get; init; }
            public int RequestNo { get; init; }
            public DateTime? PaidAt { get; init; }
            public string PaymentMethod { get; init; } = "";
            public decimal Amount { get; init; }
            public string PaymentStatus { get; init; } = "";
            public string GatewayRef { get; init; } = "";
        }

        public async Task OnGetAsync()
        {
            ClientUserId = ResolveClientUserId();
            await LoadSummaryAsync();
            Transactions = await LoadTransactionsAsync();
        }

        public async Task<IActionResult> OnGetExportAsync()
        {
            ClientUserId = ResolveClientUserId();
            var rows = await LoadTransactionsAsync();

            var sb = new StringBuilder();
            sb.AppendLine("Payment ID,Request ID,Date,Method,Amount,Status,Simulated Reference");

            foreach (var r in rows)
            {
                var dateStr = r.PaidAt.HasValue ? r.PaidAt.Value.ToString("yyyy-MM-dd HH:mm") : "";
                sb.AppendLine($"{r.TransactionId},{r.RequestNo},\"{dateStr}\",\"{EscapeCsv(r.PaymentMethod)}\",{r.Amount:F2},\"{EscapeCsv(r.PaymentStatus)}\",\"{EscapeCsv(r.GatewayRef)}\"");
            }

            return File(Encoding.UTF8.GetBytes(sb.ToString()), "text/csv", $"wasaeq-payments-{ClientUserId}.csv");
        }

        private int ResolveClientUserId()
        {
            if (int.TryParse(Request.Query["clientId"], out var qId) && qId > 0)
                return qId;

            if (User?.Identity?.IsAuthenticated == true)
            {
                var claim = User.FindFirst("user_id")?.Value ?? User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
                if (int.TryParse(claim, out var uId) && uId > 0)
                    return uId;
            }

            // Default sample client from T18.sql queries (section 17).
            return 27;
        }

        private async Task LoadSummaryAsync()
        {
            const string sql = @"
SELECT
    ISNULL(SUM(CASE WHEN payment_status IN ('Success', 'Refunded') THEN amount ELSE 0 END), 0) AS total_paid,
    ISNULL(SUM(CASE WHEN payment_status = 'Refunded' THEN amount ELSE 0 END), 0) AS total_refunded,
    MAX(paid_at) AS last_payment
FROM Wasaeq.PAYMENT_TRANSACTION
WHERE client_user_id = @client_user_id;";

            var dt = await _db.QueryAsync(sql, p =>
            {
                p.Add("@client_user_id", SqlDbType.Int).Value = ClientUserId;
            });

            if (dt.Rows.Count == 0) return;

            var row = dt.Rows[0];
            TotalPaid = row["total_paid"] == DBNull.Value ? 0m : Convert.ToDecimal(row["total_paid"]);
            Refunds = row["total_refunded"] == DBNull.Value ? 0m : Convert.ToDecimal(row["total_refunded"]);
            LastPayment = row["last_payment"] == DBNull.Value
                ? "—"
                : Convert.ToDateTime(row["last_payment"]).ToString("yyyy-MM-dd HH:mm");
        }

        private async Task<List<PaymentRow>> LoadTransactionsAsync()
        {
            var sql = new StringBuilder(@"
SELECT transaction_id, request_no, amount, payment_method, payment_status, gateway_ref, paid_at
FROM Wasaeq.PAYMENT_TRANSACTION
WHERE client_user_id = @client_user_id");

            if (!string.IsNullOrWhiteSpace(Status) && !Status.Equals("All", StringComparison.OrdinalIgnoreCase))
                sql.Append(" AND payment_status = @status");

            if (!string.IsNullOrWhiteSpace(Method) && !Method.Equals("All", StringComparison.OrdinalIgnoreCase))
                sql.Append(" AND payment_method = @method");

            if (!string.IsNullOrWhiteSpace(Search))
                sql.Append(" AND (CAST(transaction_id AS VARCHAR(20)) LIKE @search OR CAST(request_no AS VARCHAR(20)) LIKE @search OR gateway_ref LIKE @search)");

            sql.Append(" ORDER BY paid_at DESC, transaction_id DESC;");

            var dt = await _db.QueryAsync(sql.ToString(), p =>
            {
                p.Add("@client_user_id", SqlDbType.Int).Value = ClientUserId;

                if (!string.IsNullOrWhiteSpace(Status) && !Status.Equals("All", StringComparison.OrdinalIgnoreCase))
                    p.Add("@status", SqlDbType.VarChar, 50).Value = Status.Trim();

                if (!string.IsNullOrWhiteSpace(Method) && !Method.Equals("All", StringComparison.OrdinalIgnoreCase))
                    p.Add("@method", SqlDbType.VarChar, 50).Value = Method.Trim();

                if (!string.IsNullOrWhiteSpace(Search))
                    p.Add("@search", SqlDbType.VarChar, 120).Value = $"%{Search.Trim()}%";
            });

            var list = new List<PaymentRow>(dt.Rows.Count);
            foreach (DataRow r in dt.Rows)
            {
                list.Add(new PaymentRow
                {
                    TransactionId = Convert.ToInt32(r["transaction_id"]),
                    RequestNo = Convert.ToInt32(r["request_no"]),
                    Amount = Convert.ToDecimal(r["amount"]),
                    PaymentMethod = r["payment_method"]?.ToString() ?? "",
                    PaymentStatus = r["payment_status"]?.ToString() ?? "",
                    GatewayRef = r["gateway_ref"]?.ToString() ?? "",
                    PaidAt = r["paid_at"] == DBNull.Value ? null : Convert.ToDateTime(r["paid_at"])
                });
            }

            return list;
        }

        private static string EscapeCsv(string value) => value.Replace("\"", "\"\"");
    }
}