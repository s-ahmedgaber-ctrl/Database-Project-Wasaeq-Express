using System.Text.RegularExpressions;

namespace Wasaeq_Express_GUI.Data
{
    /// <summary>Small shared rules for the client's request pages (My Requests, Tracking, Edit, Cancel).</summary>
    public static class ClientRequests
    {
        /// <summary>The 7 request statuses in lifecycle order (Cancelled can happen instead of finishing).</summary>
        public static readonly string[] Stages =
        {
            "Submitted", "Courier Assigned", "Attachments Verified", "At Registry Office",
            "Document Issued", "Out for Delivery", "Delivered"
        };

        public static readonly string[] AllStatuses = Stages.Append("Cancelled").ToArray();

        /// <summary>Request ID shown to the client, e.g. R018-03.</summary>
        public static string Code(int clientId, int requestNo) => $"R{clientId:000}-{requestNo:00}";

        /// <summary>
        /// Reads what the client typed in a search box: "R018-03", "018-03", "R18-3" or just "3".
        /// Returns the request_no, or null if it is not a request ID.
        /// </summary>
        public static int? ParseCode(string? text)
        {
            if (string.IsNullOrWhiteSpace(text)) return null;
            var m = Regex.Match(text.Trim(), @"^(?:R?\d{1,3}-)?(\d{1,4})$", RegexOptions.IgnoreCase);
            return m.Success ? int.Parse(m.Groups[1].Value) : null;
        }

        /// <summary>
        /// Edit and Cancel are allowed only until courier dispatch:
        /// the request is still 'Submitted' and no courier has been assigned.
        /// </summary>
        public static bool CanChange(string status, object? courierUserId) =>
            status == "Submitted" && (courierUserId == null || courierUserId == DBNull.Value);

        /// <summary>Why a request can no longer be changed (shown to the client).</summary>
        public static string LockedReason(string status) => status switch
        {
            "Delivered" => "This request was already delivered.",
            "Cancelled" => "This request was already cancelled.",
            _ => "A courier is already working on this request, so it can no longer be edited or cancelled."
        };

        public static string PillClass(string status) => status switch
        {
            "Delivered" => "pill good",
            "Cancelled" => "pill bad",
            "Submitted" => "pill warn",
            _ => "pill"
        };
    }
}
