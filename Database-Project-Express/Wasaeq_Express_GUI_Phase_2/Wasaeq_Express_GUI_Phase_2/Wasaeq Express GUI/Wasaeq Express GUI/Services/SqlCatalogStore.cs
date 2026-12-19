using System.Data;
using System.Data.Common;

namespace Wasaeq_Express_GUI.Services;

/// <summary>SQL Server implementation of the public catalog. Every query is parameterized.</summary>
public class SqlCatalogStore : ICatalogStore
{
    private readonly IDbConnectionFactory _db;

    public SqlCatalogStore(IDbConnectionFactory db) => _db = db;

    // An agency covers an area when its zone is in that city and (if a district is given) the
    // zone lists that district. Parameters: @city, @district ('' = any district).
    private const string ZoneCoversArea = @"
z.city = @city
AND (@district = '' OR EXISTS (SELECT 1 FROM Wasaeq.SERVICE_ZONE_DISTRICT sd
                               WHERE sd.zone_id = z.zone_id AND sd.district = @district))";

    public IReadOnlyList<DocumentSummary> SearchDocuments(string? search, string? city, string? district)
    {
        using var conn = _db.Create();
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
SELECT d.doc_type_id, ISNULL(d.name, ''), ISNULL(d.base_fee, 0), ISNULL(d.description, '')
FROM Wasaeq.DOCUMENT_TYPE d
WHERE (@search = '' OR d.name LIKE '%' + @search + '%' OR d.description LIKE '%' + @search + '%')
  AND (@city = '' OR EXISTS (
        SELECT 1
        FROM Wasaeq.AGENCY_DOCUMENT_TYPE adt
        JOIN Wasaeq.GOV_AGENCY  a ON a.agency_id = adt.agency_id
        JOIN Wasaeq.SERVICE_ZONE z ON z.zone_id   = a.zone_id
        WHERE adt.doc_type_id = d.doc_type_id
          AND " + ZoneCoversArea + @"))
ORDER BY d.name";
        DbParams.AddAnsi(cmd, "@search", EscapeLike((search ?? "").Trim()));
        DbParams.AddAnsi(cmd, "@city", (city ?? "").Trim());
        DbParams.AddAnsi(cmd, "@district", (district ?? "").Trim());

        var list = new List<DocumentSummary>();
        using var r = cmd.ExecuteReader();
        while (r.Read())
            list.Add(new DocumentSummary(r.GetInt32(0), r.GetString(1), r.GetDecimal(2), r.GetString(3)));
        return list;
    }

    public AreaCatalog GetAreas()
    {
        using var conn = _db.Create();
        conn.Open();

        var cities = new List<string>();
        using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = "SELECT DISTINCT city FROM Wasaeq.SERVICE_ZONE WHERE city IS NOT NULL ORDER BY city";
            using var r = cmd.ExecuteReader();
            while (r.Read()) cities.Add(r.GetString(0));
        }

        var districts = new List<AreaOption>();
        using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = @"
SELECT z.city, sd.district
FROM Wasaeq.SERVICE_ZONE z
JOIN Wasaeq.SERVICE_ZONE_DISTRICT sd ON sd.zone_id = z.zone_id
WHERE z.city IS NOT NULL
GROUP BY z.city, sd.district
ORDER BY z.city, sd.district";
            using var r = cmd.ExecuteReader();
            while (r.Read()) districts.Add(new AreaOption(r.GetString(0), r.GetString(1)));
        }

        return new AreaCatalog(cities, districts);
    }

    public IReadOnlyList<SpeedTierInfo> GetSpeedTiers()
    {
        using var conn = _db.Create();
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
SELECT tier_id, ISNULL(tier_name, ''), ISNULL(max_hours, 0), ISNULL(extra_fee, 0)
FROM Wasaeq.DELIVERY_SPEED_TIER
ORDER BY max_hours DESC, tier_id";
        var list = new List<SpeedTierInfo>();
        using var r = cmd.ExecuteReader();
        while (r.Read())
            list.Add(new SpeedTierInfo(r.GetInt32(0), r.GetString(1), r.GetInt32(2), r.GetDecimal(3)));
        return list;
    }

    public DocumentDetails? GetDocument(int docTypeId)
    {
        using var conn = _db.Create();
        conn.Open();

        DocumentSummary? doc = null;
        using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = @"
SELECT doc_type_id, ISNULL(name, ''), ISNULL(base_fee, 0), ISNULL(description, '')
FROM Wasaeq.DOCUMENT_TYPE
WHERE doc_type_id = @id";
            DbParams.Add(cmd, "@id", docTypeId);
            using var r = cmd.ExecuteReader();
            if (r.Read())
                doc = new DocumentSummary(r.GetInt32(0), r.GetString(1), r.GetDecimal(2), r.GetString(3));
        }
        if (doc == null) return null;

        var requirements = new List<RequirementInfo>();
        using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = @"
SELECT requirement_no, ISNULL(description, ''), ISNULL(is_mandatory, 0)
FROM Wasaeq.DOCUMENT_REQUIREMENT
WHERE doc_type_id = @id
ORDER BY requirement_no";
            DbParams.Add(cmd, "@id", docTypeId);
            using var r = cmd.ExecuteReader();
            while (r.Read())
                requirements.Add(new RequirementInfo(r.GetInt32(0), r.GetString(1), r.GetBoolean(2)));
        }

        IReadOnlyList<AgencyInfo> agencies;
        using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = AgencySelect + @"
WHERE adt.doc_type_id = @id
ORDER BY z.city, a.agency_name";
            DbParams.Add(cmd, "@id", docTypeId);
            agencies = ReadAgencies(cmd);
        }

        return new DocumentDetails(doc, requirements, agencies);
    }

    public CoverageResult CheckCoverage(int? docTypeId, string city, string district)
    {
        using var conn = _db.Create();
        conn.Open();

        bool covered;
        using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = @"
SELECT CASE WHEN EXISTS (SELECT 1 FROM Wasaeq.SERVICE_ZONE z WHERE " + ZoneCoversArea + @")
            THEN 1 ELSE 0 END";
            DbParams.AddAnsi(cmd, "@city", city.Trim());
            DbParams.AddAnsi(cmd, "@district", district.Trim());
            covered = Convert.ToInt32(cmd.ExecuteScalar()) == 1;
        }

        IReadOnlyList<AgencyInfo> agencies = Array.Empty<AgencyInfo>();
        if (covered && docTypeId.HasValue)
        {
            using var cmd = conn.CreateCommand();
            cmd.CommandText = AgencySelect + @"
WHERE adt.doc_type_id = @id
  AND " + ZoneCoversArea + @"
ORDER BY a.agency_name";
            DbParams.Add(cmd, "@id", docTypeId.Value);
            DbParams.AddAnsi(cmd, "@city", city.Trim());
            DbParams.AddAnsi(cmd, "@district", district.Trim());
            agencies = ReadAgencies(cmd);
        }

        return new CoverageResult(covered, agencies);
    }

    // ---------- helpers ----------

    private const string AgencySelect = @"
SELECT a.agency_id, ISNULL(a.agency_name, ''), ISNULL(a.address, ''), ISNULL(a.working_hours, ''),
       ISNULL(z.zone_name, ''), ISNULL(z.city, '')
FROM Wasaeq.AGENCY_DOCUMENT_TYPE adt
JOIN Wasaeq.GOV_AGENCY   a ON a.agency_id = adt.agency_id
JOIN Wasaeq.SERVICE_ZONE z ON z.zone_id   = a.zone_id";

    private static IReadOnlyList<AgencyInfo> ReadAgencies(DbCommand cmd)
    {
        var list = new List<AgencyInfo>();
        using var r = cmd.ExecuteReader();
        while (r.Read())
            list.Add(new AgencyInfo(r.GetInt32(0), r.GetString(1), r.GetString(2), r.GetString(3),
                                    r.GetString(4), r.GetString(5)));
        return list;
    }

    /// <summary>Makes % _ [ literal inside a LIKE pattern.</summary>
    private static string EscapeLike(string s) =>
        s.Replace("[", "[[]").Replace("%", "[%]").Replace("_", "[_]");
}

internal static class DbParams
{
    public static void Add(DbCommand cmd, string name, object? value)
    {
        var p = cmd.CreateParameter();
        p.ParameterName = name;
        p.Value = value ?? DBNull.Value;
        cmd.Parameters.Add(p);
    }

    /// <summary>VARCHAR parameter (the catalog columns are VARCHAR).</summary>
    public static void AddAnsi(DbCommand cmd, string name, string value)
    {
        var p = cmd.CreateParameter();
        p.ParameterName = name;
        p.DbType = DbType.AnsiString;
        p.Value = value;
        cmd.Parameters.Add(p);
    }
}
