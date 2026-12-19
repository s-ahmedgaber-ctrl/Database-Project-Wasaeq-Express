using System.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using Wasaeq_Express_GUI.Data;

namespace Wasaeq_Express_GUI.Pages.Client
{
    /// <summary>All the client's requests with search, filters and paging. Edit/Cancel only while allowed.</summary>
    public class MyRequestsModel : PageModel
    {
        private const int PageSize = 10;

        [BindProperty(SupportsGet = true)] public string? Search { get; set; }
        [BindProperty(SupportsGet = true)] public string? Status { get; set; }
        [BindProperty(SupportsGet = true)] public int? AgencyId { get; set; }
        [BindProperty(SupportsGet = true)] public int PageNo { get; set; } = 1;

        public string? Notice { get; private set; }
        public DataTable Agencies { get; private set; } = new();
        public List<Row> Requests { get; private set; } = new();
        public int TotalCount { get; private set; }
        public int PageCount => Math.Max(1, (int)Math.Ceiling(TotalCount / (double)PageSize));

        public void OnGet()
        {
            if (PageNo < 1) PageNo = 1;
            if (!string.IsNullOrEmpty(Status) && !ClientRequests.AllStatuses.Contains(Status)) Status = null;

            try
            {
                // Agencies the client has used, for the filter
                Agencies = Database.Query(@"
                    SELECT DISTINCT a.agency_id, a.agency_name
                    FROM Wasaeq.SERVICE_REQUEST r
                    JOIN Wasaeq.GOV_AGENCY a ON a.agency_id = r.agency_id
                    WHERE r.client_user_id = @c
                    ORDER BY a.agency_name",
                    Database.P("@c", TestUser.ClientId));

                // Search: a request ID ("R018-03" or "3") or part of a document name
                string search = (Search ?? "").Trim();
                int? requestNo = ClientRequests.ParseCode(search);

                const string where = @"
                    WHERE r.client_user_id = @c
                      AND (@status IS NULL OR r.current_status = @status)
                      AND (@agency IS NULL OR r.agency_id = @agency)
                      AND (@s = '' OR r.request_no = @no OR d.name LIKE '%' + @s + '%')";

                SqlParameter[] p() => new[]
                {
                    Database.P("@c", TestUser.ClientId),
                    Database.P("@status", string.IsNullOrEmpty(Status) ? null : Status),
                    Database.P("@agency", AgencyId),
                    Database.P("@s", search),
                    Database.P("@no", requestNo ?? -1)
                };

                TotalCount = Convert.ToInt32(Database.Scalar(@"
                    SELECT COUNT(*)
                    FROM Wasaeq.SERVICE_REQUEST r
                    JOIN Wasaeq.DOCUMENT_TYPE d ON d.doc_type_id = r.doc_type_id" + where,
                    p()));

                if (PageNo > PageCount) PageNo = PageCount;

                var rows = Database.Query(@"
                    SELECT r.request_no, r.created_at, r.current_status, r.courier_user_id, r.total_amount,
                           d.name AS doc_name, a.agency_name
                    FROM Wasaeq.SERVICE_REQUEST r
                    JOIN Wasaeq.DOCUMENT_TYPE d ON d.doc_type_id = r.doc_type_id
                    LEFT JOIN Wasaeq.GOV_AGENCY a ON a.agency_id = r.agency_id" + where + @"
                    ORDER BY r.created_at DESC
                    OFFSET @skip ROWS FETCH NEXT @take ROWS ONLY",
                    p().Concat(new[] { Database.P("@skip", (PageNo - 1) * PageSize), Database.P("@take", PageSize) }).ToArray());

                foreach (DataRow r in rows.Rows)
                {
                    int no = Convert.ToInt32(r["request_no"]);
                    string status = r["current_status"].ToString() ?? "";
                    Requests.Add(new Row
                    {
                        RequestNo = no,
                        Code = ClientRequests.Code(TestUser.ClientId, no),
                        DocumentName = r["doc_name"].ToString() ?? "",
                        AgencyName = r["agency_name"] as string ?? "—",
                        CreatedAt = Convert.ToDateTime(r["created_at"]),
                        Status = status,
                        Total = Convert.ToDecimal(r["total_amount"]),
                        CanChange = ClientRequests.CanChange(status, r["courier_user_id"])
                    });
                }
            }
            catch (Exception ex)
            {
                Notice = "Could not load your requests from the database: " + ex.Message;
            }
        }

        /// <summary>Keeps the current filters when moving between pages.</summary>
        public Dictionary<string, string> RouteFor(int page) => new()
        {
            ["Search"] = Search ?? "",
            ["Status"] = Status ?? "",
            ["AgencyId"] = AgencyId?.ToString() ?? "",
            ["PageNo"] = page.ToString()
        };

        public class Row
        {
            public int RequestNo { get; set; }
            public string Code { get; set; } = "";
            public string DocumentName { get; set; } = "";
            public string AgencyName { get; set; } = "";
            public DateTime CreatedAt { get; set; }
            public string Status { get; set; } = "";
            public decimal Total { get; set; }
            public bool CanChange { get; set; }
        }
    }
}
