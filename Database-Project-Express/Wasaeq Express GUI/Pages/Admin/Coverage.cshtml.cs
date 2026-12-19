using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using System.Data;

namespace Wasaeq_Express_GUI.Pages.Admin
{
    public class CoverageModel : PageModel
    {
        private const string con = @"Data Source=localhost;Initial Catalog=WasaeqExpress;Integrated Security=True;Trust Server Certificate=True";
        [BindProperty] public int? RecordId { get; set; }
        [BindProperty] public string? Kind { get; set; } = "agency";
        [BindProperty] public string? Name { get; set; }
        [BindProperty] public string? Zone { get; set; }
        [BindProperty] public string? Hours { get; set; }
        [BindProperty] public string? Address { get; set; }
        [BindProperty] public string? City { get; set; }
        [BindProperty] public int? Time { get; set; }
        [BindProperty] public decimal? Fee { get; set; }
        [BindProperty] public string[]? Types { get; set; }
        [BindProperty] public string? Districts { get; set; }
        public string? Notice { get; private set; }
        public DataTable AgenciesTable { get; } = new DataTable();
        public DataTable ZonesTable { get; } = new DataTable();
        public DataTable TiersTable { get; } = new DataTable();
        public DataTable DocumentsTable { get; } = new DataTable();

        public void OnGet()
        {
            using SqlConnection con2 = new SqlConnection(con);
            try
            {
                con2.Open();
                SqlCommand cmd1 = new SqlCommand(@"SELECT A.*, Z.zone_name,
                    (SELECT COUNT(*) FROM Wasaeq.AGENCY_DOCUMENT_TYPE D WHERE D.agency_id=A.agency_id) AS document_count
                    FROM Wasaeq.GOV_AGENCY A JOIN Wasaeq.SERVICE_ZONE Z ON A.zone_id=Z.zone_id ORDER BY A.agency_id", con2);
                AgenciesTable.Load(cmd1.ExecuteReader());
                SqlCommand cmd2 = new SqlCommand(@"SELECT Z.*, (SELECT COUNT(*) FROM Wasaeq.SERVICE_ZONE_DISTRICT D WHERE D.zone_id=Z.zone_id) AS district_count
                    FROM Wasaeq.SERVICE_ZONE Z ORDER BY Z.zone_id", con2);
                ZonesTable.Load(cmd2.ExecuteReader());
                SqlCommand cmd3 = new SqlCommand("SELECT * FROM Wasaeq.DELIVERY_SPEED_TIER ORDER BY tier_id", con2);
                TiersTable.Load(cmd3.ExecuteReader());
                SqlCommand cmd4 = new SqlCommand("SELECT doc_type_id,name FROM Wasaeq.DOCUMENT_TYPE ORDER BY doc_type_id", con2);
                DocumentsTable.Load(cmd4.ExecuteReader());
            }
            finally { con2.Close(); }
        }

        public void OnGetEdit(string kind, int id)
        {
            OnGet();
            Kind = kind;
            DataTable table;
            string key;
            if (kind == "agency") { table = AgenciesTable; key = "agency_id"; }
            else if (kind == "zone") { table = ZonesTable; key = "zone_id"; }
            else if (kind == "tier") { table = TiersTable; key = "tier_id"; }
            else { Kind = "agency"; Notice = "Invalid record type."; return; }
            foreach (DataRow row in table.Rows)
            {
                if (Convert.ToInt32(row[key]) != id) continue;
                RecordId = id;
                if (kind == "agency")
                {
                    Name = row["agency_name"].ToString(); Zone = row["zone_id"].ToString();
                    Address = row["address"].ToString(); Hours = row["working_hours"].ToString();
                }
                else if (kind == "zone") { Name = row["zone_name"].ToString(); City = row["city"].ToString(); }
                else { Name = row["tier_name"].ToString(); Time = row.Field<int?>("max_hours"); Fee = row.Field<decimal?>("extra_fee"); }
                break;
            }
            if (RecordId == null) { Notice = "Record not found."; return; }
            if (kind == "tier") return;
            using SqlConnection con2 = new SqlConnection(con);
            try
            {
                con2.Open();
                string Query = kind == "agency" ? "SELECT doc_type_id FROM Wasaeq.AGENCY_DOCUMENT_TYPE WHERE agency_id=@id" : "SELECT district FROM Wasaeq.SERVICE_ZONE_DISTRICT WHERE zone_id=@id";
                SqlCommand cmd = new SqlCommand(Query, con2);
                cmd.Parameters.AddWithValue("@id", id);
                DataTable dt = new DataTable(); dt.Load(cmd.ExecuteReader());
                var values = new List<string>();
                foreach (DataRow row in dt.Rows) values.Add(row[0].ToString()!);
                if (kind == "agency") Types = values.ToArray();
                else Districts = string.Join(", ", values);
            }
            finally { con2.Close(); }
        }

        public IActionResult OnPost()
        {
            int zoneId = 0;
            if (!ModelState.IsValid || string.IsNullOrWhiteSpace(Name) || Name.Trim().Length > (Kind == "tier" ? 50 : 100) ||
                (Kind != "agency" && Kind != "zone" && Kind != "tier") ||
                (Kind == "agency" && (!int.TryParse(Zone, out zoneId) || zoneId <= 0 || string.IsNullOrWhiteSpace(Address) || Address.Length > 200 || string.IsNullOrWhiteSpace(Hours) || Hours.Length > 100)) ||
                (Kind == "zone" && (string.IsNullOrWhiteSpace(City) || City.Length > 100)) ||
                (Kind == "tier" && (Time == null || Time <= 0 || Fee == null || Fee < 0 || Fee > 99999999.99m)))
            { Notice = "Enter valid values for the selected record type."; OnGet(); return Page(); }
            var districts = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (Kind == "zone") foreach (string value in (Districts ?? "").Split(','))
            { string d = value.Trim(); if (d.Length > 100) { Notice = "District name is too long."; OnGet(); return Page(); } if (d.Length > 0) districts.Add(d); }
            var types = new HashSet<int>();
            if (Kind == "agency") foreach (string value in Types ?? Array.Empty<string>())
            { if (!int.TryParse(value, out int type) || type <= 0) { Notice = "Invalid document type."; OnGet(); return Page(); } types.Add(type); }
            using SqlConnection con2 = new SqlConnection(con);
            try
            {
                con2.Open();
                using SqlTransaction transaction = con2.BeginTransaction();
                try
                {
                    string Query;
                    // INSERT returns the new ID; UPDATE returns the existing ID.
                    if (Kind == "agency") Query = RecordId == null ? @"INSERT INTO Wasaeq.GOV_AGENCY(agency_id,agency_name,address,working_hours,zone_id)
                        OUTPUT INSERTED.agency_id SELECT ISNULL(MAX(agency_id),0)+1,@name,@address,@hours,@zone FROM Wasaeq.GOV_AGENCY WITH (UPDLOCK,HOLDLOCK)" :
                        "UPDATE Wasaeq.GOV_AGENCY SET agency_name=@name,address=@address,working_hours=@hours,zone_id=@zone OUTPUT INSERTED.agency_id WHERE agency_id=@id";
                    else if (Kind == "zone") Query = RecordId == null ? @"INSERT INTO Wasaeq.SERVICE_ZONE(zone_id,zone_name,city)
                        OUTPUT INSERTED.zone_id SELECT ISNULL(MAX(zone_id),0)+1,@name,@city FROM Wasaeq.SERVICE_ZONE WITH (UPDLOCK,HOLDLOCK)" :
                        "UPDATE Wasaeq.SERVICE_ZONE SET zone_name=@name,city=@city OUTPUT INSERTED.zone_id WHERE zone_id=@id";
                    else Query = RecordId == null ? @"INSERT INTO Wasaeq.DELIVERY_SPEED_TIER(tier_id,tier_name,max_hours,extra_fee)
                        OUTPUT INSERTED.tier_id SELECT ISNULL(MAX(tier_id),0)+1,@name,@time,@fee FROM Wasaeq.DELIVERY_SPEED_TIER WITH (UPDLOCK,HOLDLOCK)" :
                        "UPDATE Wasaeq.DELIVERY_SPEED_TIER SET tier_name=@name,max_hours=@time,extra_fee=@fee OUTPUT INSERTED.tier_id WHERE tier_id=@id";
                    SqlCommand cmd = new SqlCommand(Query, con2, transaction);
                    cmd.Parameters.AddWithValue("@name", Name.Trim());
                    if (RecordId.HasValue) cmd.Parameters.AddWithValue("@id", RecordId.Value);
                    if (Kind == "agency") { cmd.Parameters.AddWithValue("@address", Address!.Trim()); cmd.Parameters.AddWithValue("@hours", Hours!.Trim()); cmd.Parameters.AddWithValue("@zone", zoneId); }
                    else if (Kind == "zone") cmd.Parameters.AddWithValue("@city", City!.Trim());
                    else { cmd.Parameters.AddWithValue("@time", Time!.Value); cmd.Parameters.AddWithValue("@fee", Fee!.Value); }
                    object? result = cmd.ExecuteScalar();
                    if (result == null) throw new InvalidOperationException("Record not found.");
                    int id = Convert.ToInt32(result);
                    // Replace the junction records as part of the same transaction.
                    if (Kind == "agency")
                    {
                        SqlCommand clear = new SqlCommand("DELETE FROM Wasaeq.AGENCY_DOCUMENT_TYPE WHERE agency_id=@id", con2, transaction);
                        clear.Parameters.AddWithValue("@id", id); clear.ExecuteNonQuery();
                        foreach (int type in types)
                        {
                            SqlCommand add = new SqlCommand("INSERT INTO Wasaeq.AGENCY_DOCUMENT_TYPE(agency_id,doc_type_id) VALUES(@id,@type)", con2, transaction);
                            add.Parameters.AddWithValue("@id", id); add.Parameters.AddWithValue("@type", type); add.ExecuteNonQuery();
                        }
                    }
                    else if (Kind == "zone")
                    {
                        SqlCommand clear = new SqlCommand("DELETE FROM Wasaeq.SERVICE_ZONE_DISTRICT WHERE zone_id=@id", con2, transaction);
                        clear.Parameters.AddWithValue("@id", id); clear.ExecuteNonQuery();
                        foreach (string district in districts)
                        {
                            SqlCommand add = new SqlCommand("INSERT INTO Wasaeq.SERVICE_ZONE_DISTRICT(zone_id,district) VALUES(@id,@district)", con2, transaction);
                            add.Parameters.AddWithValue("@id", id); add.Parameters.AddWithValue("@district", district); add.ExecuteNonQuery();
                        }
                    }
                    transaction.Commit();
                }
                catch { transaction.Rollback(); throw; }
            }
            catch (Exception ex) when (ex is SqlException || ex is InvalidOperationException)
            { Console.WriteLine(ex.Message); Notice = "Unable to save. Check the values and existing records."; OnGet(); return Page(); }
            finally { con2.Close(); }
            return RedirectToPage();
        }

    }
}
