using System.Data.Common;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Wasaeq_Express_GUI.Services;

namespace Wasaeq_Express_GUI.Pages.Guest
{
    public class IndexModel : PageModel
    {
        private readonly ICatalogStore _catalog;

        public IndexModel(ICatalogStore catalog) => _catalog = catalog;

        [BindProperty(SupportsGet = true)]
        public string? Search { get; set; }

        /// <summary>"City|District" (district may be empty = whole city).</summary>
        [BindProperty(SupportsGet = true)]
        public string? Area { get; set; }

        public string? Notice { get; private set; }
        public bool IsError { get; private set; }

        public AreaCatalog Areas { get; private set; } = AreaCatalog.Empty;
        public IReadOnlyList<DocumentSummary> Documents { get; private set; } = Array.Empty<DocumentSummary>();
        public string? SelectedCity { get; private set; }
        public string? SelectedDistrict { get; private set; }

        public void OnGet()
        {
            try
            {
                Areas = _catalog.GetAreas();

                if (!string.IsNullOrWhiteSpace(Area))
                {
                    var parts = Area.Split('|', 2);
                    SelectedCity = parts[0].Trim();
                    SelectedDistrict = parts.Length > 1 ? parts[1].Trim() : "";
                    if (SelectedCity.Length == 0) SelectedCity = null;
                    if (SelectedDistrict.Length == 0) SelectedDistrict = null;
                }

                Documents = _catalog.SearchDocuments(Search, SelectedCity, SelectedDistrict);

                if (SelectedCity != null)
                {
                    var where = SelectedDistrict == null ? SelectedCity : $"{SelectedCity} - {SelectedDistrict}";
                    if (Documents.Count == 0)
                    {
                        Notice = $"No document services are available in {where}.";
                        IsError = true;
                    }
                    else
                    {
                        Notice = $"{Documents.Count} document service(s) available in {where}.";
                    }
                }
            }
            catch (DbException)
            {
                Notice = "The catalog is temporarily unavailable. Please try again later.";
                IsError = true;
            }
        }
    }
}
