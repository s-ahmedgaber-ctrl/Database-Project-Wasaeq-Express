namespace Wasaeq_Express_GUI.Services;

public record DocumentSummary(int Id, string Name, decimal BaseFee, string Description);

public record RequirementInfo(int Number, string Description, bool IsMandatory);

public record AgencyInfo(int Id, string Name, string Address, string WorkingHours, string ZoneName, string City);

public record SpeedTierInfo(int Id, string Name, int MaxHours, decimal ExtraFee);

public record DocumentDetails(DocumentSummary Document,
                              IReadOnlyList<RequirementInfo> Requirements,
                              IReadOnlyList<AgencyInfo> Agencies);

/// <summary>A district inside a service zone's city (one row of SERVICE_ZONE_DISTRICT).</summary>
public record AreaOption(string City, string District);

public record AreaCatalog(IReadOnlyList<string> Cities, IReadOnlyList<AreaOption> Districts)
{
    public static AreaCatalog Empty { get; } = new(Array.Empty<string>(), Array.Empty<AreaOption>());
}

/// <summary>Result of a coverage check: is the area inside a service zone, and which agencies serve it.</summary>
public record CoverageResult(bool AreaCovered, IReadOnlyList<AgencyInfo> Agencies);
