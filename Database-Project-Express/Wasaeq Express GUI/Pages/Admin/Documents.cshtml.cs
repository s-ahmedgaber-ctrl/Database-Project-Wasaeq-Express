using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using System.Data;

namespace Wasaeq_Express_GUI.Pages.Admin
{
    public class DocumentsModel : PageModel
    {
        private const string con = @"Data Source=localhost;Initial Catalog=WasaeqExpress;Integrated Security=True;Trust Server Certificate=True";
        [BindProperty] public string? DocumentName { get; set; }
        [BindProperty] public decimal? BaseFee { get; set; }
        [BindProperty] public int? DocumentId { get; set; }
        public string? Notice { get; private set; }
        public DataTable DocumentsTable { get; } = new DataTable();
        public DataTable RequirementsTable { get; } = new DataTable();

        // Shared ADO.NET code for SELECT and write operations.
        private int Run(string query, DataTable? table, params (string Name, object Value)[] parameters)
        {
            using SqlConnection connection = new SqlConnection(con);
            using SqlCommand cmd = new SqlCommand(query, connection);
            foreach (var p in parameters)
                cmd.Parameters.AddWithValue(p.Name, p.Value);
            connection.Open();
            if (table == null) return cmd.ExecuteNonQuery();
            using SqlDataReader reader = cmd.ExecuteReader();
            table.Load(reader);
            return table.Rows.Count;
        }

        public void OnGet()
        {
            Run(@"SELECT D.doc_type_id,D.name,D.base_fee,COUNT(R.requirement_no) AS requirements_count
                FROM Wasaeq.DOCUMENT_TYPE D LEFT JOIN Wasaeq.DOCUMENT_REQUIREMENT R ON D.doc_type_id=R.doc_type_id
                GROUP BY D.doc_type_id,D.name,D.base_fee ORDER BY D.doc_type_id", DocumentsTable);
        }

        private void LoadRequirements(int id)
        {
            Run(@"SELECT requirement_no,description,is_mandatory FROM Wasaeq.DOCUMENT_REQUIREMENT
                WHERE doc_type_id=@id ORDER BY requirement_no", RequirementsTable, ("@id", id));
        }

        public void OnGetEdit(int id)
        {
            OnGet();
            DocumentId = null;
            foreach (DataRow row in DocumentsTable.Rows)
            {
                if (Convert.ToInt32(row["doc_type_id"]) != id) continue;
                DocumentId = id;
                DocumentName = row["name"].ToString();
                BaseFee = Convert.ToDecimal(row["base_fee"]);
                LoadRequirements(id);
                return;
            }
            Notice = "Document not found.";
        }

        public IActionResult OnPost()
        {
            if (!ModelState.IsValid || string.IsNullOrWhiteSpace(DocumentName) || BaseFee == null || BaseFee < 0)
                return DocumentError("Please enter a valid document name and fee.");
            try
            {
                string query = DocumentId == null
                    ? @"INSERT INTO Wasaeq.DOCUMENT_TYPE(doc_type_id,name,base_fee)
                        SELECT ISNULL(MAX(doc_type_id),0)+1,@name,@fee FROM Wasaeq.DOCUMENT_TYPE WITH (UPDLOCK,HOLDLOCK)"
                    : @"UPDATE Wasaeq.DOCUMENT_TYPE SET name=@name,base_fee=@fee WHERE doc_type_id=@id";
                int rows = Run(query, null, ("@name", DocumentName.Trim()), ("@fee", BaseFee.Value), ("@id", DocumentId.GetValueOrDefault()));
                if (rows == 0) return DocumentError("Document not found.");
                return RedirectToPage();
            }
            catch (SqlException ex)
            {
                Console.WriteLine(ex.Message);
                return DocumentError("Unable to save the document. Check the name and fee.");
            }
        }

        private IActionResult DocumentError(string message)
        {
            OnGet();
            if (DocumentId.HasValue) LoadRequirements(DocumentId.Value);
            Notice = message;
            return Page();
        }

        // Shared validation and error handling for requirement operations.
        private IActionResult SaveRequirement(int id, string query, string error, params (string Name, object Value)[] parameters)
        {
            try
            {
                if (Run(query, null, parameters) != 0)
                    return RedirectToPage(new { handler = "Edit", id });
            }
            catch (SqlException ex) { Console.WriteLine(ex.Message); }
            return RequirementError(id, error);
        }

        private IActionResult RequirementError(int id, string message)
        {
            OnGetEdit(id);
            Notice = message;
            return Page();
        }

        public IActionResult OnPostAddRequirement(int documentId, string description, bool mandatory)
        {
            if (!ModelState.IsValid || string.IsNullOrWhiteSpace(description))
                return RequirementError(documentId, "Enter a valid requirement description.");
            return SaveRequirement(documentId, @"INSERT INTO Wasaeq.DOCUMENT_REQUIREMENT(doc_type_id,requirement_no,description,is_mandatory)
                SELECT @id,ISNULL(MAX(requirement_no),0)+1,@description,@mandatory
                FROM Wasaeq.DOCUMENT_REQUIREMENT WITH (UPDLOCK,HOLDLOCK) WHERE doc_type_id=@id",
                "Unable to add the requirement.", ("@id", documentId), ("@description", description.Trim()), ("@mandatory", mandatory));
        }

        public IActionResult OnPostUpdateRequirement(int documentId, int requirementNo, string description, bool mandatory)
        {
            if (!ModelState.IsValid || string.IsNullOrWhiteSpace(description))
                return RequirementError(documentId, "Enter a valid requirement description.");
            return SaveRequirement(documentId, @"UPDATE Wasaeq.DOCUMENT_REQUIREMENT SET description=@description,is_mandatory=@mandatory
                WHERE doc_type_id=@id AND requirement_no=@number", "Unable to update the requirement or requirement not found.",
                ("@id", documentId), ("@number", requirementNo), ("@description", description.Trim()), ("@mandatory", mandatory));
        }

        public IActionResult OnPostDeleteRequirement(int documentId, int requirementNo)
        {
            return SaveRequirement(documentId, @"DELETE FROM Wasaeq.DOCUMENT_REQUIREMENT WHERE doc_type_id=@id AND requirement_no=@number
                AND NOT EXISTS (SELECT 1 FROM Wasaeq.ATTACHMENT WHERE doc_type_id=@id AND requirement_no=@number)",
                "Unable to delete: requirement not found or already used by an attachment.", ("@id", documentId), ("@number", requirementNo));
        }
    }
}
