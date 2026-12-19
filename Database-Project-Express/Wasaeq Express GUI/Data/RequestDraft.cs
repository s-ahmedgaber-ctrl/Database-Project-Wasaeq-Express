using System.Text.Json;
using Microsoft.AspNetCore.Http;

namespace Wasaeq_Express_GUI.Data
{
    /// <summary>
    /// The answers of the "New Document Request" wizard while the client moves through its 4 steps.
    /// Kept in the session (nothing is written to the database until the request is created).
    /// </summary>
    public class RequestDraft
    {
        private const string SessionKey = "RequestDraft";

        // Draft ID: names the temporary folder that holds the files uploaded in step 3
        public string DraftId { get; set; } = Guid.NewGuid().ToString("N");

        // Page that opened the wizard; Close / Cancel / after saving go back there
        public string? ReturnUrl { get; set; }

        // Step 1 - Document
        public int? AgencyId { get; set; }
        public int? DocTypeId { get; set; }

        // Step 2 - Applicant / delivery address
        public string? Street { get; set; }
        public string? District { get; set; }
        public string? City { get; set; }

        // Step 3 - Attachments (one file per requirement)
        public List<DraftFile> Files { get; set; } = new();

        // Step 4 - Delivery speed and total (total is always recalculated from the database)
        public int? TierId { get; set; }
        public decimal? Total { get; set; }

        public class DraftFile
        {
            public int RequirementNo { get; set; }
            public string OriginalName { get; set; } = "";
            public string TempPath { get; set; } = "";   // full path of the temporary file
            public string FileType { get; set; } = "";   // PDF | JPG | JPEG | PNG
        }

        // ----- session helpers -----

        public static RequestDraft Load(ISession session)
        {
            var json = session.GetString(SessionKey);
            return string.IsNullOrEmpty(json)
                ? new RequestDraft()
                : JsonSerializer.Deserialize<RequestDraft>(json) ?? new RequestDraft();
        }

        public void Save(ISession session) =>
            session.SetString(SessionKey, JsonSerializer.Serialize(this));

        public static void Clear(ISession session) => session.Remove(SessionKey);

        // ----- which steps are complete -----

        public bool Step1Done => AgencyId.HasValue && DocTypeId.HasValue;
        public bool Step2Done => Step1Done && !string.IsNullOrWhiteSpace(Street)
                                 && !string.IsNullOrWhiteSpace(District) && !string.IsNullOrWhiteSpace(City);
    }
}
