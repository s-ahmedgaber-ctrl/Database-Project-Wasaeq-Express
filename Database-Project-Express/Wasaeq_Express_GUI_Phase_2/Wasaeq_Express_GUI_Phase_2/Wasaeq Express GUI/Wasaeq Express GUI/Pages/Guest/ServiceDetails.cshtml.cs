using System.Data.Common;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Wasaeq_Express_GUI.Services;

namespace Wasaeq_Express_GUI.Pages.Guest
{
    public class ServiceDetailsModel : PageModel
    {
        private readonly ICatalogStore _catalog;

        public ServiceDetailsModel(ICatalogStore catalog) => _catalog = catalog;

        [BindProperty(SupportsGet = true)]
        public int? Id { get; set; }

        [BindProperty(SupportsGet = true)]
        public string? City { get; set; }

        [BindProperty(SupportsGet = true)]
        public string? District { get; set; }

        public string? Notice { get; private set; }
        public bool IsError { get; private set; }

        public DocumentDetails? Document { get; private set; }
        public AreaCatalog Areas { get; private set; } = AreaCatalog.Empty;
        public IReadOnlyList<SpeedTierInfo> Tiers { get; private set; } = Array.Empty<SpeedTierInfo>();
        public decimal? ExpressSurcharge { get; private set; }
        public CoverageResult? Coverage { get; private set; }

        public void OnGet()
        {
            try
            {
                Areas = _catalog.GetAreas();
                Tiers = _catalog.GetSpeedTiers();
                ExpressSurcharge = Tiers
                    .FirstOrDefault(t => t.Name.Equals("Express", StringComparison.OrdinalIgnoreCase))?.ExtraFee;

                if (Id.HasValue)
                {
                    Document = _catalog.GetDocument(Id.Value);
                    if (Document == null)
                    {
                        Notice = "This document service was not found.";
                        IsError = true;
                    }
                }

                if (!string.IsNullOrWhiteSpace(City))
                    Coverage = _catalog.CheckCoverage(Document?.Document.Id, City, District ?? "");
            }
            catch (DbException)
            {
                Notice = "The catalog is temporarily unavailable. Please try again later.";
                IsError = true;
            }
        }
    }
}
