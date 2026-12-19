-- ---------------------------------------------------------------
-- T18_GuestQueries.sql   (run in SSMS after T18.sql)
-- The exact queries used by the Guest pages (SqlCatalogStore).
-- Change the DECLARE values and check that the results look right.
-- ---------------------------------------------------------------
USE WasaeqExpress;
GO

DECLARE @search   VARCHAR(100) = '';          -- e.g. 'birth'  ('' = no text filter)
DECLARE @city     VARCHAR(100) = 'Giza';      -- '' = all areas
DECLARE @district VARCHAR(100) = 'Dokki';     -- '' = whole city
DECLARE @id       INT          = 1;           -- document type for details / coverage

-- 1) Guest/Index: documents (filtered by text and by area)
SELECT d.doc_type_id, ISNULL(d.name, '') AS name, ISNULL(d.base_fee, 0) AS base_fee, ISNULL(d.description, '') AS description
FROM Wasaeq.DOCUMENT_TYPE d
WHERE (@search = '' OR d.name LIKE '%' + @search + '%' OR d.description LIKE '%' + @search + '%')
  AND (@city = '' OR EXISTS (
        SELECT 1
        FROM Wasaeq.AGENCY_DOCUMENT_TYPE adt
        JOIN Wasaeq.GOV_AGENCY   a ON a.agency_id = adt.agency_id
        JOIN Wasaeq.SERVICE_ZONE z ON z.zone_id   = a.zone_id
        WHERE adt.doc_type_id = d.doc_type_id
          AND z.city = @city
          AND (@district = '' OR EXISTS (SELECT 1 FROM Wasaeq.SERVICE_ZONE_DISTRICT sd
                                         WHERE sd.zone_id = z.zone_id AND sd.district = @district))))
ORDER BY d.name;

-- 2) Area dropdowns
SELECT DISTINCT city FROM Wasaeq.SERVICE_ZONE WHERE city IS NOT NULL ORDER BY city;

SELECT z.city, sd.district
FROM Wasaeq.SERVICE_ZONE z
JOIN Wasaeq.SERVICE_ZONE_DISTRICT sd ON sd.zone_id = z.zone_id
WHERE z.city IS NOT NULL
GROUP BY z.city, sd.district
ORDER BY z.city, sd.district;

-- 3) Speed tiers (Express surcharge = extra_fee of the tier named 'Express')
SELECT tier_id, ISNULL(tier_name, ''), ISNULL(max_hours, 0), ISNULL(extra_fee, 0)
FROM Wasaeq.DELIVERY_SPEED_TIER
ORDER BY max_hours DESC, tier_id;

-- 4) Guest/ServiceDetails: requirements and agencies of one document
SELECT requirement_no, ISNULL(description, ''), ISNULL(is_mandatory, 0)
FROM Wasaeq.DOCUMENT_REQUIREMENT
WHERE doc_type_id = @id
ORDER BY requirement_no;

SELECT a.agency_id, ISNULL(a.agency_name, ''), ISNULL(a.address, ''), ISNULL(a.working_hours, ''),
       ISNULL(z.zone_name, ''), ISNULL(z.city, '')
FROM Wasaeq.AGENCY_DOCUMENT_TYPE adt
JOIN Wasaeq.GOV_AGENCY   a ON a.agency_id = adt.agency_id
JOIN Wasaeq.SERVICE_ZONE z ON z.zone_id   = a.zone_id
WHERE adt.doc_type_id = @id
ORDER BY z.city, a.agency_name;

-- 5) Coverage check: is the area inside a zone? (1 = covered)
SELECT CASE WHEN EXISTS (
         SELECT 1 FROM Wasaeq.SERVICE_ZONE z
         WHERE z.city = @city
           AND (@district = '' OR EXISTS (SELECT 1 FROM Wasaeq.SERVICE_ZONE_DISTRICT sd
                                          WHERE sd.zone_id = z.zone_id AND sd.district = @district)))
       THEN 1 ELSE 0 END AS area_covered;

-- 6) Coverage check: agencies in that area that issue the document
SELECT a.agency_id, a.agency_name, a.address, a.working_hours, z.zone_name, z.city
FROM Wasaeq.AGENCY_DOCUMENT_TYPE adt
JOIN Wasaeq.GOV_AGENCY   a ON a.agency_id = adt.agency_id
JOIN Wasaeq.SERVICE_ZONE z ON z.zone_id   = a.zone_id
WHERE adt.doc_type_id = @id
  AND z.city = @city
  AND (@district = '' OR EXISTS (SELECT 1 FROM Wasaeq.SERVICE_ZONE_DISTRICT sd
                                 WHERE sd.zone_id = z.zone_id AND sd.district = @district))
ORDER BY a.agency_name;
GO
