using System;
using System.Data;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using WasaeqExpress.Data;

namespace Wasaeq_Express_GUI.Pages.Client
{
    public class TicketThreadModel : PageModel
    {
        private readonly Database _db;

        public TicketThreadModel(Database db)
        {
            _db = db;
        }

        [BindProperty(SupportsGet = true)]
        public int TicketId { get; set; }

        [BindProperty]
        public string? Reply { get; set; }

        public bool Found { get; private set; }
        public int ClientUserId { get; private set; } = 27;
        public string TicketType { get; private set; } = "—";
        public string Subject { get; private set; } = "—";
        public string Description { get; private set; } = string.Empty;
        public string Status { get; private set; } = "Open";
        public int? RequestNo { get; private set; }
        public DateTime? CreatedAt { get; private set; }
        public DateTime? ResolvedAt { get; private set; }
        public string? ResolutionNote { get; private set; }

        public string? Notice { get; private set; }
        public bool NoticeIsError { get; private set; }

        public async Task OnGetAsync(int? ticketId)
        {
            if (ticketId.HasValue && ticketId.Value > 0)
                TicketId = ticketId.Value;

            if (TicketId <= 0)
            {
                NoticeIsError = true;
                Notice = "No ticketId was provided.";
                return;
            }

            await LoadTicketAsync();
        }

        public async Task<IActionResult> OnPostReplyAsync(int ticketId)
        {
            TicketId = ticketId;
            await LoadTicketAsync();
            if (!Found)
                return Page();

            if (string.IsNullOrWhiteSpace(Reply))
            {
                NoticeIsError = true;
                Notice = "Please enter a reply before sending.";
                return Page();
            }

            var stamp = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm");
            var appended = string.IsNullOrWhiteSpace(ResolutionNote)
                ? $"[{stamp} Client] {Reply.Trim()}"
                : $"{ResolutionNote}\n[{stamp} Client] {Reply.Trim()}";

            try
            {
                const string sql = @"
UPDATE Wasaeq.SUPPORT_TICKET
SET resolution_note = @note,
    status = CASE WHEN LOWER(status) = 'open' THEN 'In Progress' ELSE status END
WHERE ticket_id = @ticket_id;";

                await _db.ExecuteAsync(sql, p =>
                {
                    p.Add("@note", SqlDbType.VarChar, -1).Value = appended;
                    p.Add("@ticket_id", SqlDbType.Int).Value = TicketId;
                });

                Reply = null;
                NoticeIsError = false;
                Notice = "Reply saved to ticket.";
            }
            catch (SqlException ex)
            {
                NoticeIsError = true;
                Notice = $"Database error while saving reply: {ex.Message}";
            }

            await LoadTicketAsync();
            return Page();
        }

        public async Task<IActionResult> OnPostCloseAsync(int ticketId)
        {
            TicketId = ticketId;
            await LoadTicketAsync();
            if (!Found)
                return Page();

            var stamp = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm");
            var note = string.IsNullOrWhiteSpace(Reply)
                ? ResolutionNote
                : (string.IsNullOrWhiteSpace(ResolutionNote)
                    ? $"[{stamp} Closed] {Reply.Trim()}"
                    : $"{ResolutionNote}\n[{stamp} Closed] {Reply.Trim()}");

            try
            {
                const string sql = @"
UPDATE Wasaeq.SUPPORT_TICKET
SET status = 'Closed',
    resolved_at = COALESCE(resolved_at, GETDATE()),
    resolution_note = COALESCE(@note, resolution_note)
WHERE ticket_id = @ticket_id;";

                await _db.ExecuteAsync(sql, p =>
                {
                    p.Add("@ticket_id", SqlDbType.Int).Value = TicketId;
                    p.Add("@note", SqlDbType.VarChar, -1).Value = (object?)note ?? DBNull.Value;
                });

                Reply = null;
                NoticeIsError = false;
                Notice = $"Ticket #{TicketId} marked as Closed.";
            }
            catch (SqlException ex)
            {
                NoticeIsError = true;
                Notice = $"Database error while closing ticket: {ex.Message}";
            }

            await LoadTicketAsync();
            return Page();
        }

        private async Task LoadTicketAsync()
        {
            try
            {
                const string sql = @"
SELECT ticket_id, ticket_type, subject, description, status, created_at, resolved_at, resolution_note, client_user_id, request_no
FROM Wasaeq.SUPPORT_TICKET
WHERE ticket_id = @ticket_id;";

                var dt = await _db.QueryAsync(sql, p =>
                {
                    p.Add("@ticket_id", SqlDbType.Int).Value = TicketId;
                });

                if (dt.Rows.Count == 0)
                {
                    Found = false;
                    NoticeIsError = true;
                    Notice = $"Ticket #{TicketId} was not found.";
                    return;
                }

                var r = dt.Rows[0];
                Found = true;
                TicketId = Convert.ToInt32(r["ticket_id"]);
                TicketType = r["ticket_type"]?.ToString() ?? "—";
                Subject = r["subject"]?.ToString() ?? "—";
                Description = r["description"]?.ToString() ?? string.Empty;
                Status = r["status"]?.ToString() ?? "Open";
                ClientUserId = r["client_user_id"] == DBNull.Value ? 27 : Convert.ToInt32(r["client_user_id"]);
                RequestNo = r["request_no"] == DBNull.Value ? null : Convert.ToInt32(r["request_no"]);
                CreatedAt = r["created_at"] == DBNull.Value ? null : Convert.ToDateTime(r["created_at"]);
                ResolvedAt = r["resolved_at"] == DBNull.Value ? null : Convert.ToDateTime(r["resolved_at"]);
                ResolutionNote = r["resolution_note"] == DBNull.Value ? null : r["resolution_note"].ToString();
            }
            catch (SqlException ex)
            {
                Found = false;
                NoticeIsError = true;
                Notice = $"Could not load ticket: {ex.Message}";
            }
        }
    }
}