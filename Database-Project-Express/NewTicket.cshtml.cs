using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using WasaeqExpress.Data;

namespace Wasaeq_Express_GUI.Pages.Client
{
    public class NewTicketModel : PageModel
    {
        private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            ".pdf", ".jpg", ".jpeg", ".png"
        };

        private readonly Database _db;
        private readonly IWebHostEnvironment _env;

        public NewTicketModel(Database db, IWebHostEnvironment env)
        {
            _db = db;
            _env = env;
        }

        [BindProperty(SupportsGet = true)]
        public int ClientId { get; set; } = 27;

        [BindProperty]
        public string? Category { get; set; }

        [BindProperty]
        public string? Priority { get; set; }

        [BindProperty]
        public string? Subject { get; set; }

        [BindProperty]
        public string? Description { get; set; }

        [BindProperty]
        public int? RequestNo { get; set; }

        [BindProperty]
        public IFormFile? Attachment { get; set; }

        public List<int> ClientRequests { get; private set; } = new();
        public string? Notice { get; private set; }
        public bool NoticeIsError { get; private set; }

        public async Task OnGetAsync(int? clientId)
        {
            if (clientId.HasValue && clientId.Value > 0)
                ClientId = clientId.Value;

            await LoadRequestsAsync();
        }

        public async Task<IActionResult> OnPostAsync(int? clientId)
        {
            if (clientId.HasValue && clientId.Value > 0)
                ClientId = clientId.Value;

            await LoadRequestsAsync();

            if (string.IsNullOrWhiteSpace(Category) ||
                string.IsNullOrWhiteSpace(Subject) ||
                string.IsNullOrWhiteSpace(Description))
            {
                NoticeIsError = true;
                Notice = "Please choose a category, enter a subject, and describe your issue.";
                return Page();
            }

            string finalDescription = Description.Trim();

            if (Attachment is { Length: > 0 })
            {
                var ext = Path.GetExtension(Attachment.FileName);
                if (string.IsNullOrWhiteSpace(ext) || !AllowedExtensions.Contains(ext))
                {
                    NoticeIsError = true;
                    Notice = "Unsupported attachment type. Allowed: .pdf, .jpg, .jpeg, .png.";
                    return Page();
                }

                var uploadsDir = Path.Combine(_env.WebRootPath, "uploads", "tickets");
                Directory.CreateDirectory(uploadsDir);

                var safeName = $"{Guid.NewGuid():N}{ext.ToLowerInvariant()}";
                var fullPath = Path.Combine(uploadsDir, safeName);

                await using (var stream = new FileStream(fullPath, FileMode.Create))
                {
                    await Attachment.CopyToAsync(stream);
                }

                finalDescription += $"\n\nAttachment: /uploads/tickets/{safeName}";
            }

            var ticketType = string.IsNullOrWhiteSpace(Priority)
                ? Category.Trim()
                : $"{Category.Trim()} ({Priority.Trim()})";

            try
            {
                const string sql = @"
DECLARE @next_id INT = ISNULL((SELECT MAX(ticket_id) FROM Wasaeq.SUPPORT_TICKET), 0) + 1;

INSERT INTO Wasaeq.SUPPORT_TICKET
    (ticket_id, ticket_type, subject, description, status, created_at, client_user_id, request_client_user_id, request_no)
VALUES
    (@next_id, @ticket_type, @subject, @description, 'Open', GETDATE(), @client_user_id, @request_client_user_id, @request_no);";

                await _db.ExecuteAsync(sql, p =>
                {
                    p.Add("@ticket_type", SqlDbType.VarChar, 100).Value = ticketType;
                    p.Add("@subject", SqlDbType.VarChar, 200).Value = Subject.Trim();
                    p.Add("@description", SqlDbType.VarChar, -1).Value = finalDescription;
                    p.Add("@client_user_id", SqlDbType.Int).Value = ClientId;
                    p.Add("@request_client_user_id", SqlDbType.Int).Value =
                        RequestNo.HasValue ? ClientId : DBNull.Value;
                    p.Add("@request_no", SqlDbType.Int).Value =
                        RequestNo.HasValue ? RequestNo.Value : DBNull.Value;
                });

                return RedirectToPage("/Client/Support", new { clientId = ClientId, status = "Open" });
            }
            catch (SqlException ex)
            {
                NoticeIsError = true;
                Notice = $"Database error while creating ticket: {ex.Message}";
                return Page();
            }
        }

        private async Task LoadRequestsAsync()
        {
            try
            {
                const string sql = @"
SELECT request_no
FROM Wasaeq.SERVICE_REQUEST
WHERE client_user_id = @client_id
ORDER BY request_no DESC;";

                var dt = await _db.QueryAsync(sql, p =>
                {
                    p.Add("@client_id", SqlDbType.Int).Value = ClientId;
                });

                ClientRequests = dt.Rows
                    .Cast<DataRow>()
                    .Select(r => Convert.ToInt32(r["request_no"]))
                    .ToList();
            }
            catch
            {
                ClientRequests.Clear();
            }
        }
    }
}