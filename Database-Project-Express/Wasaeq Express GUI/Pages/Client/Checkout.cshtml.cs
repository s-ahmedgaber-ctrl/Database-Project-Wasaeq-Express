using System.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Wasaeq_Express_GUI.Data;

namespace Wasaeq_Express_GUI.Pages.Client
{
    /// <summary>
    /// Wizard step 4: choose the delivery speed; the total comes from database prices
    /// (DOCUMENT_TYPE.base_fee + DELIVERY_SPEED_TIER.extra_fee).
    /// "Submit &amp; Pay Request" goes to the Secure Payment page, which creates the request
    /// only after the payment succeeds (see RequestCreator).
    /// </summary>
    public class CheckoutModel : PageModel
    {
        private readonly IWebHostEnvironment _env;
        public CheckoutModel(IWebHostEnvironment env) => _env = env;

        public string? Notice { get; private set; }

        // Page that opened the wizard (kept in the draft)
        public string ReturnUrl => ReturnTo.Get(RequestDraft.Load(HttpContext.Session).ReturnUrl, "/Client/Index");
        public DataTable Tiers { get; private set; } = new();

        [BindProperty(SupportsGet = true)] public int? TierId { get; set; }

        // Summary
        public string DocumentName { get; private set; } = "";
        public string AgencyName { get; private set; } = "";
        public string Address { get; private set; } = "";
        public int FileCount { get; private set; }
        public decimal BaseFee { get; private set; }
        public decimal ExtraFee { get; private set; }
        public decimal Total => BaseFee + ExtraFee;

        public IActionResult OnGet()
        {
            var draft = RequestDraft.Load(HttpContext.Session);
            var back = StepToFix(draft);
            if (back != null) return RedirectToPage(back);

            TierId ??= draft.TierId;
            Load(draft);
            return Page();
        }

        /// <summary>"Submit &amp; Pay Request": save the speed and total in the draft, then go to payment.</summary>
        public IActionResult OnPostPay()
        {
            var draft = RequestDraft.Load(HttpContext.Session);
            var back = StepToFix(draft);
            if (back != null) return RedirectToPage(back);

            draft.TierId = TierId;
            var problem = RequestCreator.Validate(draft);
            if (problem != null)
            {
                Notice = problem;
                Load(draft);
                return Page();
            }

            try
            {
                var fees = RequestCreator.GetFees(draft.DocTypeId!.Value, TierId!.Value);
                draft.Total = fees.BaseFee + fees.ExtraFee;
            }
            catch (Exception ex)
            {
                Notice = ex.Message;
                Load(draft);
                return Page();
            }
            draft.Save(HttpContext.Session);
            return RedirectToPage("/Client/Payment");
        }

        /// <summary>
        /// TEMPORARY (testing only, until Mariam's payment page is connected):
        /// creates the request without a payment so the wizard can be tested end to end.
        /// Remove this handler and its button before the final submission.
        /// </summary>
        public IActionResult OnPostTestSave()
        {
            var draft = RequestDraft.Load(HttpContext.Session);
            var back = StepToFix(draft);
            if (back != null) return RedirectToPage(back);

            draft.TierId = TierId;
            string root = RequestCreator.StorageRoot(_env);
            try
            {
                int requestNo = 0;
                Database.Transaction((con, tx) =>
                {
                    requestNo = RequestCreator.Create(draft, TestUser.ClientId, root, con, tx);
                });

                string returnTo = ReturnTo.Get(draft.ReturnUrl, "/Client/Index");
                RequestCreator.DeleteDraftFiles(draft, root);
                RequestDraft.Clear(HttpContext.Session);
                TempData["Message"] = $"Request R{TestUser.ClientId:000}-{requestNo:00} was created (test save, no payment).";
                return LocalRedirect(returnTo);
            }
            catch (Exception ex)
            {
                Notice = "The request was not saved: " + ex.Message;
                Load(draft);
                return Page();
            }
        }

        /// <summary>Sends the client back to the first unfinished step.</summary>
        private static string? StepToFix(RequestDraft d)
        {
            if (!d.Step1Done) return "/Client/RequestDocument";
            if (!d.Step2Done) return "/Client/Applicant";
            return null;
        }

        private void Load(RequestDraft draft)
        {
            try
            {
                Tiers = Database.Query(
                    "SELECT tier_id, tier_name, max_hours, extra_fee FROM Wasaeq.DELIVERY_SPEED_TIER ORDER BY extra_fee, max_hours DESC");
                if (TierId == null && Tiers.Rows.Count > 0)
                    TierId = Convert.ToInt32(Tiers.Rows[0]["tier_id"]);

                var info = Database.Query(@"
                    SELECT d.name, d.base_fee, a.agency_name
                    FROM Wasaeq.DOCUMENT_TYPE d, Wasaeq.GOV_AGENCY a
                    WHERE d.doc_type_id = @d AND a.agency_id = @a",
                    Database.P("@d", draft.DocTypeId), Database.P("@a", draft.AgencyId));
                if (info.Rows.Count > 0)
                {
                    DocumentName = info.Rows[0]["name"].ToString() ?? "";
                    AgencyName = info.Rows[0]["agency_name"].ToString() ?? "";
                    BaseFee = Convert.ToDecimal(info.Rows[0]["base_fee"]);
                }

                var tier = Tiers.Rows.Cast<DataRow>().FirstOrDefault(r => Convert.ToInt32(r["tier_id"]) == TierId);
                ExtraFee = tier == null ? 0 : Convert.ToDecimal(tier["extra_fee"]);

                Address = $"{draft.Street}, {draft.District}, {draft.City}";
                FileCount = draft.Files.Count(f => System.IO.File.Exists(f.TempPath));
            }
            catch (Exception ex)
            {
                Notice = "Could not load prices from the database: " + ex.Message;
            }
        }
    }
}
