using System.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Wasaeq_Express_GUI.Data;

namespace Wasaeq_Express_GUI.Pages.Client
{
    /// <summary>Wizard step 1: choose the government agency, then a document type that agency issues.</summary>
    public class RequestDocumentModel : PageModel
    {
        private readonly IWebHostEnvironment _env;
        public RequestDocumentModel(IWebHostEnvironment env) => _env = env;

        public string? Notice { get; private set; }
        public DataTable Agencies { get; private set; } = new();
        public DataTable Documents { get; private set; } = new();

        [BindProperty(SupportsGet = true)] public int? AgencyId { get; set; }
        [BindProperty] public int? DocTypeId { get; set; }

        // Page that opened the wizard (?returnUrl=...); kept in the draft for all 4 steps
        [BindProperty(SupportsGet = true, Name = "returnUrl")] public string? From { get; set; }
        public string ReturnUrl => ReturnTo.Get(RequestDraft.Load(HttpContext.Session).ReturnUrl, "/Client/Index");

        public void OnGet(bool restart = false)
        {
            var draft = RequestDraft.Load(HttpContext.Session);
            if (restart)
            {
                RequestCreator.DeleteDraftFiles(draft, RequestCreator.StorageRoot(_env));
                RequestDraft.Clear(HttpContext.Session);
                draft = new RequestDraft { ReturnUrl = draft.ReturnUrl };
                draft.Save(HttpContext.Session);
            }
            if (!string.IsNullOrEmpty(From))
            {
                draft.ReturnUrl = ReturnTo.Get(From, "/Client/Index", "/Client/RequestDocument");
                draft.Save(HttpContext.Session);
            }

            AgencyId ??= draft.AgencyId;
            if (AgencyId == draft.AgencyId) DocTypeId = draft.DocTypeId;
            LoadLists();
        }

        public IActionResult OnPost()
        {
            if (AgencyId == null || DocTypeId == null)
            {
                Notice = "Choose a government agency and a document type.";
                LoadLists();
                return Page();
            }

            // The agency must really issue this document (AGENCY_DOCUMENT_TYPE)
            var offered = Convert.ToInt32(Database.Scalar(
                "SELECT COUNT(*) FROM Wasaeq.AGENCY_DOCUMENT_TYPE WHERE agency_id = @a AND doc_type_id = @d",
                Database.P("@a", AgencyId), Database.P("@d", DocTypeId)));
            if (offered == 0)
            {
                Notice = "This agency does not issue the selected document. Choose another one.";
                LoadLists();
                return Page();
            }

            var draft = RequestDraft.Load(HttpContext.Session);
            if (draft.DocTypeId != DocTypeId)
            {
                // Different document = different required attachments, so earlier uploads no longer apply
                RequestCreator.DeleteDraftFiles(draft, RequestCreator.StorageRoot(_env));
                draft.Files.Clear();
            }
            draft.AgencyId = AgencyId;
            draft.DocTypeId = DocTypeId;
            draft.Save(HttpContext.Session);

            return RedirectToPage("/Client/Applicant");
        }

        private void LoadLists()
        {
            try
            {
                Agencies = Database.Query(@"
                    SELECT a.agency_id, a.agency_name, a.address
                    FROM Wasaeq.GOV_AGENCY a
                    WHERE EXISTS (SELECT 1 FROM Wasaeq.AGENCY_DOCUMENT_TYPE ad WHERE ad.agency_id = a.agency_id)
                    ORDER BY a.agency_name");

                if (AgencyId != null)
                {
                    Documents = Database.Query(@"
                        SELECT d.doc_type_id, d.name, d.base_fee, d.description
                        FROM Wasaeq.DOCUMENT_TYPE d
                        JOIN Wasaeq.AGENCY_DOCUMENT_TYPE ad ON ad.doc_type_id = d.doc_type_id
                        WHERE ad.agency_id = @a
                        ORDER BY d.name",
                        Database.P("@a", AgencyId));
                }
            }
            catch (Exception ex)
            {
                Notice = "Could not load the catalog from the database: " + ex.Message;
            }
        }
    }
}
