using System.Data;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Wasaeq_Express_GUI.Data;

namespace Wasaeq_Express_GUI.Pages
{
    /// <summary>Checks the database connection and shows the row count of every table.</summary>
    public class DbTestModel : PageModel
    {
        public bool Connected { get; private set; }
        public string? DatabaseName { get; private set; }
        public string? ServerName { get; private set; }
        public string? ErrorMessage { get; private set; }
        public DataTable? Tables { get; private set; }

        public void OnGet()
        {
            try
            {
                DatabaseName = Database.Scalar("SELECT DB_NAME()")?.ToString();
                ServerName = Database.Scalar("SELECT @@SERVERNAME")?.ToString();
                Tables = Database.Query(@"
                    SELECT t.name AS TableName, SUM(p.rows) AS [RowCount]
                    FROM sys.tables t
                    JOIN sys.partitions p ON p.object_id = t.object_id AND p.index_id IN (0, 1)
                    WHERE SCHEMA_NAME(t.schema_id) = @schema
                    GROUP BY t.name
                    ORDER BY t.name",
                    Database.P("@schema", "Wasaeq"));
                Connected = true;
            }
            catch (Exception ex)
            {
                ErrorMessage = ex.Message;
            }
        }
    }
}
