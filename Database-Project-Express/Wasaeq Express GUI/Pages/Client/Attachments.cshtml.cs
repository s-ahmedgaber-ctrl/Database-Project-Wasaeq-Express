using System.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Wasaeq_Express_GUI.Data;

namespace Wasaeq_Express_GUI.Pages.Client
{
    /// <summary>
    /// Wizard step 3: upload one file for each DOCUMENT_REQUIREMENT of the chosen document.
    /// Files wait in Uploads/drafts/{draft id}/ until the request is created.
    /// </summary>
    public class AttachmentsModel : PageModel
    {
        private const long MaxBytes = 5 * 1024 * 1024;   // 5 MB
        private static readonly string[] Allowed = { ".pdf", ".jpg", ".jpeg", ".png" };

        private readonly IWebHostEnvironment _env;
        public AttachmentsModel(IWebHostEnvironment env) => _env = env;

        public string? Notice { get; private set; }
        public string? Success { get; private set; }
        public string DocumentName { get; private set; } = "";
        public List<RequirementRow> Requirements { get; private set; } = new();
        public bool AllMandatoryUploaded => Requirements.Where(r => r.Mandatory).All(r => r.UploadedName != null);

        public IActionResult OnGet()
        {
            var draft = RequestDraft.Load(HttpContext.Session);
            if (!draft.Step2Done) return RedirectToPage(draft.Step1Done ? "/Client/Applicant" : "/Client/RequestDocument");
            Load(draft);
            return Page();
        }

        /// <summary>"Upload" button: saves the chosen files and stays on this step.</summary>
        public IActionResult OnPostUpload()
        {
            var draft = RequestDraft.Load(HttpContext.Session);
            if (!draft.Step2Done) return RedirectToPage("/Client/RequestDocument");

            Load(draft);
            int saved = SaveUploads(draft);
            Load(draft);
            if (Notice == null)
                Success = saved == 0 ? "Choose a file first." : $"{saved} file(s) uploaded.";
            return Page();
        }

        /// <summary>"Next" button: saves any chosen files, then continues only if every required file is there.</summary>
        public IActionResult OnPostNext()
        {
            var draft = RequestDraft.Load(HttpContext.Session);
            if (!draft.Step2Done) return RedirectToPage("/Client/RequestDocument");

            Load(draft);
            SaveUploads(draft);
            Load(draft);

            if (Notice != null) return Page();
            if (!AllMandatoryUploaded)
            {
                Notice = "Upload every required attachment before continuing.";
                return Page();
            }
            return RedirectToPage("/Client/Checkout");
        }

        /// <summary>Checks and stores each chosen file (input name "file_{requirement_no}"). Returns how many were saved.</summary>
        private int SaveUploads(RequestDraft draft)
        {
            string dir = Path.Combine(RequestCreator.StorageRoot(_env), "drafts", draft.DraftId);
            int saved = 0;

            foreach (var req in Requirements)
            {
                var file = Request.Form.Files.GetFile($"file_{req.RequirementNo}");
                if (file == null || file.Length == 0) continue;

                string ext = Path.GetExtension(file.FileName).ToLowerInvariant();
                if (!Allowed.Contains(ext))
                {
                    Notice = $"\"{file.FileName}\": only PDF, JPG or PNG files are accepted.";
                    continue;
                }
                if (file.Length > MaxBytes)
                {
                    Notice = $"\"{file.FileName}\" is larger than 5 MB.";
                    continue;
                }
                if (!ContentMatches(file, ext))
                {
                    Notice = $"\"{file.FileName}\" is not a real {ext.TrimStart('.').ToUpper()} file.";
                    continue;
                }

                Directory.CreateDirectory(dir);

                // Replace an earlier upload for the same requirement
                var old = draft.Files.FirstOrDefault(f => f.RequirementNo == req.RequirementNo);
                if (old != null)
                {
                    if (System.IO.File.Exists(old.TempPath)) System.IO.File.Delete(old.TempPath);
                    draft.Files.Remove(old);
                }

                string path = Path.Combine(dir, $"req{req.RequirementNo}{ext}");
                using (var stream = System.IO.File.Create(path))
                    file.CopyTo(stream);

                draft.Files.Add(new RequestDraft.DraftFile
                {
                    RequirementNo = req.RequirementNo,
                    OriginalName = Path.GetFileName(file.FileName),
                    TempPath = path,
                    FileType = ext == ".jpeg" ? "JPEG" : ext.TrimStart('.').ToUpper()
                });
                saved++;
            }

            draft.Save(HttpContext.Session);
            return saved;
        }

        /// <summary>Checks the first bytes, so a renamed .exe cannot pass as a .pdf.</summary>
        private static bool ContentMatches(IFormFile file, string ext)
        {
            var head = new byte[8];
            using (var s = file.OpenReadStream())
                s.ReadExactly(head, 0, (int)Math.Min(8, file.Length));

            return ext switch
            {
                ".pdf" => head[0] == 0x25 && head[1] == 0x50 && head[2] == 0x44 && head[3] == 0x46,   // %PDF
                ".png" => head[0] == 0x89 && head[1] == 0x50 && head[2] == 0x4E && head[3] == 0x47,   // .PNG
                _ => head[0] == 0xFF && head[1] == 0xD8                                               // JPEG
            };
        }

        private void Load(RequestDraft draft)
        {
            try
            {
                DocumentName = Database.Scalar(
                    "SELECT name FROM Wasaeq.DOCUMENT_TYPE WHERE doc_type_id = @d",
                    Database.P("@d", draft.DocTypeId))?.ToString() ?? "";

                var rows = Database.Query(@"
                    SELECT requirement_no, description, is_mandatory
                    FROM Wasaeq.DOCUMENT_REQUIREMENT
                    WHERE doc_type_id = @d
                    ORDER BY is_mandatory DESC, requirement_no",
                    Database.P("@d", draft.DocTypeId));

                Requirements = rows.Rows.Cast<DataRow>().Select(r =>
                {
                    int no = Convert.ToInt32(r["requirement_no"]);
                    var file = draft.Files.FirstOrDefault(f => f.RequirementNo == no && System.IO.File.Exists(f.TempPath));
                    return new RequirementRow
                    {
                        RequirementNo = no,
                        Description = r["description"].ToString() ?? "",
                        Mandatory = r["is_mandatory"] != DBNull.Value && Convert.ToBoolean(r["is_mandatory"]),
                        UploadedName = file?.OriginalName
                    };
                }).ToList();
            }
            catch (Exception ex)
            {
                Notice = "Could not load the required attachments: " + ex.Message;
            }
        }

        public class RequirementRow
        {
            public int RequirementNo { get; set; }
            public string Description { get; set; } = "";
            public bool Mandatory { get; set; }
            public string? UploadedName { get; set; }
        }
    }
}
