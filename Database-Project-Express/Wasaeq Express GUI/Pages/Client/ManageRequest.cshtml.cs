using System.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using Wasaeq_Express_GUI.Data;

namespace Wasaeq_Express_GUI.Pages.Client
{
    /// <summary>
    /// Edit a request before courier dispatch: delivery address, delivery speed (total recalculated
    /// from database prices) and replacing attachments (a replaced file goes back to 'Pending').
    /// </summary>
    public class ManageRequestModel : PageModel
    {
        private readonly IWebHostEnvironment _env;
        public ManageRequestModel(IWebHostEnvironment env) => _env = env;

        [BindProperty(SupportsGet = true)] public int? No { get; set; }
        [BindProperty] public string? Street { get; set; }
        [BindProperty] public string? DistrictCity { get; set; }   // "Heliopolis|Cairo"
        [BindProperty] public int? TierId { get; set; }
        [BindProperty(SupportsGet = true)] public string? ReturnUrl { get; set; }

        public string? Notice { get; private set; }
        public bool Found { get; private set; }
        public bool CanChange { get; private set; }
        public string Code { get; private set; } = "";
        public string Status { get; private set; } = "";
        public string DocumentName { get; private set; } = "";
        public decimal BaseFee { get; private set; }
        public decimal CurrentTotal { get; private set; }

        public DataTable Tiers { get; private set; } = new();
        public DataTable Districts { get; private set; } = new();
        public DataTable Files { get; private set; } = new();

        public void OnGet()
        {
            ReturnUrl = ReturnTo.Get(ReturnUrl, "/Client/MyRequests", "/Client/ManageRequest");
            if (Load(fillForm: true) && !CanChange)
                Notice = ClientRequests.LockedReason(Status);
        }

        public IActionResult OnPost()
        {
            ReturnUrl = ReturnTo.Get(ReturnUrl, "/Client/MyRequests", "/Client/ManageRequest");
            if (!Load(fillForm: false)) return Page();
            if (!CanChange)
            {
                Notice = ClientRequests.LockedReason(Status);
                return Page();
            }

            // ----- validate -----
            string street = (Street ?? "").Trim();
            var parts = (DistrictCity ?? "").Split('|');
            if (street.Length == 0 || street.Length > 100 || parts.Length != 2)
            {
                Notice = "Enter the street (up to 100 characters) and choose a district.";
                return Page();
            }
            var covered = Convert.ToInt32(Database.Scalar(@"
                SELECT COUNT(*) FROM Wasaeq.SERVICE_ZONE_DISTRICT d
                JOIN Wasaeq.SERVICE_ZONE z ON z.zone_id = d.zone_id
                WHERE d.district = @district AND z.city = @city",
                Database.P("@district", parts[0]), Database.P("@city", parts[1])));
            if (covered == 0)
            {
                Notice = "We do not deliver to that district yet. Choose one from the list.";
                return Page();
            }

            var tier = Tiers.Rows.Cast<DataRow>().FirstOrDefault(t => Convert.ToInt32(t["tier_id"]) == TierId);
            if (tier == null)
            {
                Notice = "Choose a delivery service level.";
                return Page();
            }
            decimal newTotal = BaseFee + Convert.ToDecimal(tier["extra_fee"]);

            // Replacement files: input name "file_{attachment_no}"
            var replacements = new List<(int AttachmentNo, IFormFile File)>();
            foreach (DataRow f in Files.Rows)
            {
                int a = Convert.ToInt32(f["attachment_no"]);
                var file = Request.Form.Files.GetFile($"file_{a}");
                if (file == null || file.Length == 0) continue;
                var error = UploadRules.Check(file);
                if (error != null)
                {
                    Notice = error;
                    return Page();
                }
                replacements.Add((a, file));
            }

            // ----- save (one transaction) -----
            try
            {
                string folder = Path.Combine(RequestCreator.StorageRoot(_env), Code);
                Database.Transaction((con, tx) =>
                {
                    // The WHERE repeats the rule, so if a courier was assigned a moment ago nothing is changed
                    int changed = Exec(con, tx, @"
                        UPDATE Wasaeq.SERVICE_REQUEST
                        SET delivery_street = @street, delivery_district = @district, delivery_city = @city,
                            tier_id = @tier, total_amount = @total
                        WHERE client_user_id = @c AND request_no = @n
                          AND current_status = 'Submitted' AND courier_user_id IS NULL",
                        new SqlParameter("@street", street),
                        new SqlParameter("@district", parts[0]),
                        new SqlParameter("@city", parts[1]),
                        new SqlParameter("@tier", TierId),
                        new SqlParameter("@total", newTotal),
                        new SqlParameter("@c", TestUser.ClientId),
                        new SqlParameter("@n", No));
                    if (changed == 0)
                        throw new InvalidOperationException("A courier was just assigned, so this request can no longer be edited.");

                    foreach (var (attachmentNo, file) in replacements)
                    {
                        Directory.CreateDirectory(folder);
                        string ext = Path.GetExtension(file.FileName).ToLowerInvariant();
                        string fileName = $"attachment_{attachmentNo}{ext}";

                        Exec(con, tx, @"
                            UPDATE Wasaeq.ATTACHMENT
                            SET file_path = @path, file_type = @type, uploaded_at = GETDATE(),
                                verification_status = 'Pending'
                            WHERE client_user_id = @c AND request_no = @n AND attachment_no = @a",
                            new SqlParameter("@path", $"uploads/{Code}/{fileName}"),
                            new SqlParameter("@type", UploadRules.FileType(file.FileName)),
                            new SqlParameter("@c", TestUser.ClientId),
                            new SqlParameter("@n", No),
                            new SqlParameter("@a", attachmentNo));

                        // Remove an older copy with a different extension, then save the new file
                        foreach (var old in Directory.GetFiles(folder, $"attachment_{attachmentNo}.*"))
                            System.IO.File.Delete(old);
                        using var stream = System.IO.File.Create(Path.Combine(folder, fileName));
                        file.CopyTo(stream);
                    }
                });

                decimal diff = newTotal - CurrentTotal;
                TempData["Message"] = $"Changes to {Code} were saved." +
                    (diff > 0 ? $" Price difference: +{diff:0.00} EGP to pay."
                     : diff < 0 ? $" Price difference: {diff:0.00} EGP to refund." : "") +
                    (replacements.Count > 0 ? $" {replacements.Count} attachment(s) replaced and waiting for verification." : "");
                return LocalRedirect(ReturnUrl);
            }
            catch (Exception ex)
            {
                Notice = "Nothing was saved: " + ex.Message;
                return Page();
            }
        }

        /// <summary>Loads the request and the lists. Returns false if the request is not the client's.</summary>
        private bool Load(bool fillForm)
        {
            try
            {
                if (No == null)
                {
                    Notice = "No request selected. Open one from My Requests.";
                    return false;
                }

                var req = Database.Query(@"
                    SELECT r.current_status, r.courier_user_id, r.total_amount, r.tier_id,
                           r.delivery_street, r.delivery_district, r.delivery_city,
                           d.name AS doc_name, d.base_fee
                    FROM Wasaeq.SERVICE_REQUEST r
                    JOIN Wasaeq.DOCUMENT_TYPE d ON d.doc_type_id = r.doc_type_id
                    WHERE r.client_user_id = @c AND r.request_no = @n",
                    Database.P("@c", TestUser.ClientId), Database.P("@n", No));
                if (req.Rows.Count == 0)
                {
                    Notice = "That request was not found in your account.";
                    return false;
                }

                var r = req.Rows[0];
                Found = true;
                Code = ClientRequests.Code(TestUser.ClientId, No.Value);
                Status = r["current_status"].ToString() ?? "";
                CanChange = ClientRequests.CanChange(Status, r["courier_user_id"]);
                DocumentName = r["doc_name"].ToString() ?? "";
                BaseFee = Convert.ToDecimal(r["base_fee"]);
                CurrentTotal = Convert.ToDecimal(r["total_amount"]);

                if (fillForm)
                {
                    Street = r["delivery_street"] as string;
                    DistrictCity = $"{r["delivery_district"]}|{r["delivery_city"]}";
                    TierId = Convert.ToInt32(r["tier_id"]);
                }

                Tiers = Database.Query(
                    "SELECT tier_id, tier_name, max_hours, extra_fee FROM Wasaeq.DELIVERY_SPEED_TIER ORDER BY extra_fee, max_hours DESC");
                Districts = Database.Query(@"
                    SELECT DISTINCT d.district, z.city
                    FROM Wasaeq.SERVICE_ZONE_DISTRICT d
                    JOIN Wasaeq.SERVICE_ZONE z ON z.zone_id = d.zone_id
                    ORDER BY z.city, d.district");
                Files = Database.Query(@"
                    SELECT t.attachment_no, q.description AS requirement, t.file_type, t.verification_status
                    FROM Wasaeq.ATTACHMENT t
                    JOIN Wasaeq.DOCUMENT_REQUIREMENT q ON q.doc_type_id = t.doc_type_id AND q.requirement_no = t.requirement_no
                    WHERE t.client_user_id = @c AND t.request_no = @n
                    ORDER BY t.attachment_no",
                    Database.P("@c", TestUser.ClientId), Database.P("@n", No));
                return true;
            }
            catch (Exception ex)
            {
                Notice = "Could not load the request from the database: " + ex.Message;
                return false;
            }
        }

        private static int Exec(SqlConnection con, SqlTransaction tx, string sql, params SqlParameter[] ps)
        {
            using var cmd = new SqlCommand(sql, con, tx);
            cmd.Parameters.AddRange(ps);
            return cmd.ExecuteNonQuery();
        }
    }
}
