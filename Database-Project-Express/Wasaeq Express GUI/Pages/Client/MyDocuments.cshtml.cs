using System.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Wasaeq_Express_GUI.Data;

namespace Wasaeq_Express_GUI.Pages.Client
{
    /// <summary>
    /// My Documents:
    ///  1) Document history - the client's DELIVERED requests (the documents they received).
    ///  2) My attachments   - every file the client uploaded, linked to its request and requirement,
    ///                        with its verification status and a download link.
    /// </summary>
    public class MyDocumentsModel : PageModel
    {
        private readonly IWebHostEnvironment _env;
        public MyDocumentsModel(IWebHostEnvironment env) => _env = env;

        [BindProperty(SupportsGet = true)] public string? Search { get; set; }

        // The schema has no validity/expiry column, so the old "Validity" filter is replaced by a document-type filter
        [BindProperty(SupportsGet = true)] public int? DocTypeId { get; set; }

        public string? Notice { get; private set; }
        public DataTable DocumentTypes { get; private set; } = new();
        public List<DeliveredDoc> Documents { get; private set; } = new();
        public List<AttachmentRow> Attachments { get; private set; } = new();

        public void OnGet() => Load();

        /// <summary>Download one of the client's own attachments (Uploads/R018-11/attachment_1.jpg).</summary>
        public IActionResult OnGetFile(int requestNo, int attachmentNo)
        {
            var path = Database.Scalar(@"
                SELECT file_path FROM Wasaeq.ATTACHMENT
                WHERE client_user_id = @c AND request_no = @n AND attachment_no = @a",
                Database.P("@c", TestUser.ClientId),          // only the signed-in client's files
                Database.P("@n", requestNo),
                Database.P("@a", attachmentNo))?.ToString();

            if (path == null) return NotFound();

            // file_path is "uploads/R018-11/attachment_1.jpg" -> <project>/Uploads/R018-11/attachment_1.jpg
            string root = Path.GetFullPath(RequestCreator.StorageRoot(_env));
            string relative = path.StartsWith("uploads/", StringComparison.OrdinalIgnoreCase) ? path.Substring(8) : path;
            string full = Path.GetFullPath(Path.Combine(root, relative));

            // Never serve anything outside the Uploads folder
            if (!full.StartsWith(root + Path.DirectorySeparatorChar) || !System.IO.File.Exists(full))
            {
                Notice = "This file is not stored on this computer (sample data has database rows but no real files).";
                Load();
                return Page();
            }

            string contentType = Path.GetExtension(full).ToLowerInvariant() switch
            {
                ".pdf" => "application/pdf",
                ".png" => "image/png",
                _ => "image/jpeg"
            };
            return PhysicalFile(full, contentType, Path.GetFileName(full));
        }

        /// <summary>"Request again": starts the wizard with the same agency and document already chosen.</summary>
        public IActionResult OnPostRequestAgain(int agencyId, int docTypeId)
        {
            var old = RequestDraft.Load(HttpContext.Session);
            RequestCreator.DeleteDraftFiles(old, RequestCreator.StorageRoot(_env));

            var draft = new RequestDraft { AgencyId = agencyId, DocTypeId = docTypeId, ReturnUrl = "/Client/MyDocuments" };
            draft.Save(HttpContext.Session);
            return RedirectToPage("/Client/RequestDocument", new { AgencyId = agencyId });
        }

        private void Load()
        {
            try
            {
                DocumentTypes = Database.Query(@"
                    SELECT DISTINCT d.doc_type_id, d.name
                    FROM Wasaeq.SERVICE_REQUEST r
                    JOIN Wasaeq.DOCUMENT_TYPE d ON d.doc_type_id = r.doc_type_id
                    WHERE r.client_user_id = @c
                    ORDER BY d.name",
                    Database.P("@c", TestUser.ClientId));

                // 1) Delivered documents (delivery time = the 'Delivered' entry of STATUS_LOG)
                string search = (Search ?? "").Trim();
                var docs = Database.Query(@"
                    SELECT r.request_no, r.agency_id, r.doc_type_id, r.created_at, r.total_amount,
                           d.name AS doc_name, a.agency_name, cu.full_name AS courier_name,
                           (SELECT MAX(l.logged_at) FROM Wasaeq.STATUS_LOG l
                            WHERE l.client_user_id = r.client_user_id AND l.request_no = r.request_no
                              AND l.status_value = 'Delivered') AS delivered_at,
                           (SELECT COUNT(*) FROM Wasaeq.ATTACHMENT t
                            WHERE t.client_user_id = r.client_user_id AND t.request_no = r.request_no) AS files
                    FROM Wasaeq.SERVICE_REQUEST r
                    JOIN Wasaeq.DOCUMENT_TYPE d ON d.doc_type_id = r.doc_type_id
                    LEFT JOIN Wasaeq.GOV_AGENCY a ON a.agency_id = r.agency_id
                    LEFT JOIN Wasaeq.[USER] cu ON cu.user_id = r.courier_user_id
                    WHERE r.client_user_id = @c
                      AND r.current_status = 'Delivered'
                      AND (@doc IS NULL OR r.doc_type_id = @doc)
                      AND (@s = '' OR d.name LIKE '%' + @s + '%' OR a.agency_name LIKE '%' + @s + '%')
                    ORDER BY r.created_at DESC",
                    Database.P("@c", TestUser.ClientId),
                    Database.P("@doc", DocTypeId),
                    Database.P("@s", search));

                foreach (DataRow r in docs.Rows)
                {
                    int no = Convert.ToInt32(r["request_no"]);
                    Documents.Add(new DeliveredDoc
                    {
                        RequestNo = no,
                        Code = $"R{TestUser.ClientId:000}-{no:00}",
                        DocTypeId = Convert.ToInt32(r["doc_type_id"]),
                        AgencyId = r["agency_id"] == DBNull.Value ? null : Convert.ToInt32(r["agency_id"]),
                        DocumentName = r["doc_name"].ToString() ?? "",
                        AgencyName = r["agency_name"] as string ?? "—",
                        CourierName = r["courier_name"] as string ?? "—",
                        RequestedAt = Convert.ToDateTime(r["created_at"]),
                        DeliveredAt = r["delivered_at"] == DBNull.Value ? null : Convert.ToDateTime(r["delivered_at"]),
                        Amount = Convert.ToDecimal(r["total_amount"]),
                        FileCount = Convert.ToInt32(r["files"])
                    });
                }

                // 2) Every attachment the client uploaded, with the requirement it answers
                var files = Database.Query(@"
                    SELECT t.request_no, t.attachment_no, t.file_type, t.uploaded_at, t.verification_status,
                           q.description AS requirement, d.name AS doc_name
                    FROM Wasaeq.ATTACHMENT t
                    JOIN Wasaeq.DOCUMENT_REQUIREMENT q ON q.doc_type_id = t.doc_type_id AND q.requirement_no = t.requirement_no
                    JOIN Wasaeq.DOCUMENT_TYPE d ON d.doc_type_id = t.doc_type_id
                    WHERE t.client_user_id = @c
                    ORDER BY t.request_no DESC, t.attachment_no",
                    Database.P("@c", TestUser.ClientId));

                foreach (DataRow r in files.Rows)
                {
                    int no = Convert.ToInt32(r["request_no"]);
                    Attachments.Add(new AttachmentRow
                    {
                        RequestNo = no,
                        AttachmentNo = Convert.ToInt32(r["attachment_no"]),
                        Code = $"R{TestUser.ClientId:000}-{no:00}",
                        DocumentName = r["doc_name"].ToString() ?? "",
                        Requirement = r["requirement"].ToString() ?? "",
                        FileType = r["file_type"].ToString() ?? "",
                        UploadedAt = r["uploaded_at"] == DBNull.Value ? null : Convert.ToDateTime(r["uploaded_at"]),
                        Status = r["verification_status"].ToString() ?? ""
                    });
                }
            }
            catch (Exception ex)
            {
                Notice = "Could not load your documents from the database: " + ex.Message;
            }
        }

        public static string PillClass(string status) => status switch
        {
            "Verified" => "pill good",
            "Rejected" => "pill bad",
            _ => "pill warn"
        };

        public class DeliveredDoc
        {
            public int RequestNo { get; set; }
            public string Code { get; set; } = "";
            public int DocTypeId { get; set; }
            public int? AgencyId { get; set; }
            public string DocumentName { get; set; } = "";
            public string AgencyName { get; set; } = "";
            public string CourierName { get; set; } = "";
            public DateTime RequestedAt { get; set; }
            public DateTime? DeliveredAt { get; set; }
            public decimal Amount { get; set; }
            public int FileCount { get; set; }
        }

        public class AttachmentRow
        {
            public int RequestNo { get; set; }
            public int AttachmentNo { get; set; }
            public string Code { get; set; } = "";
            public string DocumentName { get; set; } = "";
            public string Requirement { get; set; } = "";
            public string FileType { get; set; } = "";
            public DateTime? UploadedAt { get; set; }
            public string Status { get; set; } = "";
        }
    }
}
