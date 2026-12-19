namespace Wasaeq_Express_GUI.Data
{
    /// <summary>
    /// "Go back to where I came from" for the pop-up pages (wizard, Tracking, Edit, Cancel).
    /// The page that opens a pop-up passes its own address as ?returnUrl=...; the pop-up shows that
    /// page behind itself, and its Close / Cancel / Save buttons go back there instead of the dashboard.
    /// </summary>
    public static class ReturnTo
    {
        /// <summary>The address of the current page, e.g. "/Client/MyRequests?Status=Submitted".</summary>
        public static string Here(HttpRequest request) => $"{request.Path}{request.QueryString}";

        /// <summary>
        /// Returns url if it is a safe address inside this site (and not the pop-up itself), otherwise fallback.
        /// Only local addresses are accepted, so a link cannot send the client to another website.
        /// </summary>
        public static string Get(string? url, string fallback, string? selfPath = null)
        {
            if (string.IsNullOrWhiteSpace(url)) return fallback;
            if (!url.StartsWith('/') || url.StartsWith("//") || url.StartsWith("/\\")) return fallback;
            if (selfPath != null)
            {
                string path = url.Split('?')[0];
                if (path.Equals(selfPath, StringComparison.OrdinalIgnoreCase)) return fallback;
            }
            return url;
        }
    }
}
