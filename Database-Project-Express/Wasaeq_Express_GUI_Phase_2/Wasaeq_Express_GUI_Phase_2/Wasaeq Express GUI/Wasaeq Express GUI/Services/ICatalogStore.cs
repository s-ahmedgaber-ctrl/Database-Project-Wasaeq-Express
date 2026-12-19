namespace Wasaeq_Express_GUI.Services;

/// <summary>Read-only access to the public catalog (Guest pages).</summary>
public interface ICatalogStore
{
    /// <summary>Documents matching the text and, when a city is given, issued by an agency whose zone covers that area.</summary>
    IReadOnlyList<DocumentSummary> SearchDocuments(string? search, string? city, string? district);

    AreaCatalog GetAreas();

    IReadOnlyList<SpeedTierInfo> GetSpeedTiers();

    DocumentDetails? GetDocument(int docTypeId);

    /// <summary>Is the city/district inside a service zone, and (when a document is given) which agencies there issue it.</summary>
    CoverageResult CheckCoverage(int? docTypeId, string city, string district);
}

/// <summary>Used when no database is configured: the catalog is simply empty.</summary>
public class EmptyCatalogStore : ICatalogStore
{
    public IReadOnlyList<DocumentSummary> SearchDocuments(string? search, string? city, string? district) =>
        Array.Empty<DocumentSummary>();
    public AreaCatalog GetAreas() => AreaCatalog.Empty;
    public IReadOnlyList<SpeedTierInfo> GetSpeedTiers() => Array.Empty<SpeedTierInfo>();
    public DocumentDetails? GetDocument(int docTypeId) => null;
    public CoverageResult CheckCoverage(int? docTypeId, string city, string district) =>
        new(false, Array.Empty<AgencyInfo>());
}
