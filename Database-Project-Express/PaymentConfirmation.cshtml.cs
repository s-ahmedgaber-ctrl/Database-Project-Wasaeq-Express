using System;
using System.Data;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using WasaeqExpress.Data;

namespace Wasaeq_Express_GUI.Pages.Client
{
    public class PaymentConfirmationModel : PageModel
    {
        private readonly Database _db;

        public PaymentConfirmationModel(Database db)
        {
            _db = db;
        }

        public bool Found { get; private set; }
        public int TransactionId { get; private set; }
        public int RequestNo { get; private set; }
        public int ClientUserId { get; private set; }
        public decimal Amount { get; private set; }
        public string PaymentMethod { get; private set; } = "—";
        public string PaymentStatus { get; private set; } = "—";
        public string GatewayRef { get; private set; } = "—";
        public DateTime? PaidAt { get; private set; }
        public string? Notice { get; private set; }

        public async Task OnGetAsync(int? transactionId)
        {
            if (!transactionId.HasValue || transactionId.Value <= 0)
            {
                Notice = "No transactionId was provided.";
                return;
            }

            await LoadTransactionAsync(transactionId.Value);
        }

        public async Task<IActionResult> OnGetDownloadAsync(int transactionId)
        {
            if (transactionId <= 0)
                return NotFound();

            await LoadTransactionAsync(transactionId);
            if (!Found)
                return NotFound();

            var sb = new StringBuilder();
            sb.AppendLine("Wasaeq Express - Simulated Payment Receipt");
            sb.AppendLine("==========================================");
            sb.AppendLine($"Transaction ID : #{TransactionId}");
            sb.AppendLine($"Request ID     : #{RequestNo}");
            sb.AppendLine($"Client User ID : {ClientUserId}");
            sb.AppendLine($"Amount Paid    : {Amount:0.00} EGP");
            sb.AppendLine($"Payment Method : {PaymentMethod}");
            sb.AppendLine($"Status         : {PaymentStatus}");
            sb.AppendLine($"Reference      : {GatewayRef}");
            sb.AppendLine($"Date & Time    : {(PaidAt.HasValue ? PaidAt.Value.ToString("yyyy-MM-dd HH:mm") : "—")}");
            sb.AppendLine("Note           : Simulated receipt (no real payment gateway).");

            return File(
                Encoding.UTF8.GetBytes(sb.ToString()),
                "text/plain; charset=utf-8",
                $"wasaeq-receipt-{TransactionId}.txt");
        }

        private async Task LoadTransactionAsync(int transactionId)
        {
            const string sql = @"
SELECT transaction_id, request_no, client_user_id, amount, payment_method, payment_status, gateway_ref, paid_at
FROM Wasaeq.PAYMENT_TRANSACTION
WHERE transaction_id = @transaction_id;";

            var dt = await _db.QueryAsync(sql, p =>
            {
                p.Add("@transaction_id", SqlDbType.Int).Value = transactionId;
            });

            if (dt.Rows.Count == 0)
            {
                Found = false;
                Notice = $"Transaction #{transactionId} was not found.";
                return;
            }

            var r = dt.Rows[0];
            Found = true;
            TransactionId = Convert.ToInt32(r["transaction_id"]);
            RequestNo = Convert.ToInt32(r["request_no"]);
            ClientUserId = Convert.ToInt32(r["client_user_id"]);
            Amount = Convert.ToDecimal(r["amount"]);
            PaymentMethod = r["payment_method"]?.ToString() ?? "—";
            PaymentStatus = r["payment_status"]?.ToString() ?? "—";
            GatewayRef = string.IsNullOrWhiteSpace(r["gateway_ref"]?.ToString()) ? "—" : r["gateway_ref"]!.ToString()!;
            PaidAt = r["paid_at"] == DBNull.Value ? null : Convert.ToDateTime(r["paid_at"]);
        }
    }
}