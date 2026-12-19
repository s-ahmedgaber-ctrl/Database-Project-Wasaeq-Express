using System.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Wasaeq_Express_GUI.Data;

namespace Wasaeq_Express_GUI.Pages.Client
{
    /// <summary>Wizard step 2: applicant details (read from the client's account) and the delivery address.</summary>
    public class ApplicantModel : PageModel
    {
        public string? Notice { get; private set; }

        // Page that opened the wizard (kept in the draft)
        public string ReturnUrl => ReturnTo.Get(RequestDraft.Load(HttpContext.Session).ReturnUrl, "/Client/Index");

        // Shown read-only: they belong to the signed-in client's account, not to the request
        public string HolderName { get; private set; } = "";
        public string NationalId { get; private set; } = "";

        // Districts the service covers (SERVICE_ZONE_DISTRICT + the zone's city)
        public DataTable Districts { get; private set; } = new();

        [BindProperty] public string? Street { get; set; }
        [BindProperty] public string? DistrictCity { get; set; }   // "Heliopolis|Cairo"

        public IActionResult OnGet()
        {
            var draft = RequestDraft.Load(HttpContext.Session);
            if (!draft.Step1Done) return RedirectToPage("/Client/RequestDocument");

            LoadClient(out var defStreet, out var defDistrict, out var defCity);

            // Draft values first; otherwise the client's default address
            Street = draft.Street ?? defStreet;
            var district = draft.District ?? defDistrict;
            var city = draft.City ?? defCity;
            if (!string.IsNullOrEmpty(district) && !string.IsNullOrEmpty(city))
                DistrictCity = district + "|" + city;

            return Page();
        }

        public IActionResult OnPost()
        {
            var draft = RequestDraft.Load(HttpContext.Session);
            if (!draft.Step1Done) return RedirectToPage("/Client/RequestDocument");

            var parts = (DistrictCity ?? "").Split('|');
            string street = (Street ?? "").Trim();

            if (street.Length == 0 || street.Length > 100 || parts.Length != 2)
            {
                Notice = "Enter the street (up to 100 characters) and choose a district.";
                LoadClient(out _, out _, out _);
                return Page();
            }

            // The district must be one the service covers
            var covered = Convert.ToInt32(Database.Scalar(@"
                SELECT COUNT(*)
                FROM Wasaeq.SERVICE_ZONE_DISTRICT d
                JOIN Wasaeq.SERVICE_ZONE z ON z.zone_id = d.zone_id
                WHERE d.district = @district AND z.city = @city",
                Database.P("@district", parts[0]), Database.P("@city", parts[1])));
            if (covered == 0)
            {
                Notice = "We do not deliver to that district yet. Choose one from the list.";
                LoadClient(out _, out _, out _);
                return Page();
            }

            draft.Street = street;
            draft.District = parts[0];
            draft.City = parts[1];
            draft.Save(HttpContext.Session);

            return RedirectToPage("/Client/Attachments");
        }

        private void LoadClient(out string? street, out string? district, out string? city)
        {
            street = district = city = null;
            try
            {
                var client = Database.Query(@"
                    SELECT u.full_name, c.national_id, c.default_street, c.default_district, c.default_city
                    FROM Wasaeq.[USER] u
                    JOIN Wasaeq.CLIENT c ON c.user_id = u.user_id
                    WHERE u.user_id = @id",
                    Database.P("@id", TestUser.ClientId));

                if (client.Rows.Count > 0)
                {
                    var r = client.Rows[0];
                    HolderName = r["full_name"].ToString() ?? "";
                    NationalId = r["national_id"].ToString() ?? "";
                    street = r["default_street"] as string;
                    district = r["default_district"] as string;
                    city = r["default_city"] as string;
                }

                Districts = Database.Query(@"
                    SELECT DISTINCT d.district, z.city
                    FROM Wasaeq.SERVICE_ZONE_DISTRICT d
                    JOIN Wasaeq.SERVICE_ZONE z ON z.zone_id = d.zone_id
                    ORDER BY z.city, d.district");
            }
            catch (Exception ex)
            {
                Notice = "Could not load your details from the database: " + ex.Message;
            }
        }
    }
}
