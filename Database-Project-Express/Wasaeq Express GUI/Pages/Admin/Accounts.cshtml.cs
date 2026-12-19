using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using System.Data;
using System.Net.Mail;

namespace Wasaeq_Express_GUI.Pages.Admin
{
    public class AccountsModel : PageModel
    {
        private const string con = @"Data Source=localhost;Initial Catalog=WasaeqExpress;Integrated Security=True;Trust Server Certificate=True";
        [BindProperty] public string? FullName { get; set; }
        [BindProperty] public string? Username { get; set; }
        [BindProperty] public string? Email { get; set; }
        [BindProperty] public string? Password { get; set; }
        [BindProperty] public string? ConfirmPassword { get; set; }
        public string? Notice { get; private set; }
        public DataTable AdminsTable { get; } = new DataTable();

        public void OnGet()
        {
            using SqlConnection con2 = new SqlConnection(con);
            try
            {
                con2.Open();
                SqlCommand cmd = new SqlCommand(@"SELECT U.user_id,U.full_name,U.username,U.account_status,A.privilege_level
                    FROM Wasaeq.[USER] U JOIN Wasaeq.ADMIN A ON U.user_id=A.user_id ORDER BY U.user_id", con2);
                AdminsTable.Load(cmd.ExecuteReader());
            }
            catch (SqlException ex) { Console.WriteLine(ex.Message); Notice = "Unable to load administrators."; }
            finally { con2.Close(); }
        }

        public IActionResult OnPost()
        {
            // Require a real authenticated administrator before creating privileged accounts.
            if (User.Identity?.IsAuthenticated != true || !User.IsInRole("Admin"))
                return StatusCode(403);
            if (!int.TryParse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value, out int adminId))
                return StatusCode(403);
            if (!ModelState.IsValid || string.IsNullOrWhiteSpace(FullName) || FullName.Trim().Length > 100 ||
                string.IsNullOrWhiteSpace(Username) || Username.Trim().Length > 50 ||
                string.IsNullOrWhiteSpace(Email) || Email.Trim().Length > 100 || !MailAddress.TryCreate(Email.Trim(), out _) ||
                string.IsNullOrEmpty(Password) || Password.Length < 8 || Password.Length > 128 || Password != ConfirmPassword)
            {
                Notice = "Enter valid account details and matching passwords (8–128 characters).";
                OnGet(); return Page();
            }
            // ASP.NET Core Identity hash; login must use the matching verifier.
            string hash = new PasswordHasher<string>().HashPassword(Username.Trim(), Password);
            using SqlConnection con2 = new SqlConnection(con);
            try
            {
                con2.Open();
                using SqlTransaction transaction = con2.BeginTransaction(IsolationLevel.Serializable);
                try
                {
                    SqlCommand permission = new SqlCommand(@"SELECT COUNT(*) FROM Wasaeq.ADMIN A JOIN Wasaeq.[USER] U ON A.user_id=U.user_id
                        WHERE A.user_id=@admin AND A.privilege_level='Super Admin' AND U.account_status='Active'", con2, transaction);
                    permission.Parameters.AddWithValue("@admin", adminId);
                    if (Convert.ToInt32(permission.ExecuteScalar()) != 1) { transaction.Rollback(); return StatusCode(403); }
                    SqlCommand check = new SqlCommand("SELECT COUNT(*) FROM Wasaeq.[USER] WHERE username=@username OR email=@email", con2, transaction);
                    check.Parameters.AddWithValue("@username", Username.Trim());
                    check.Parameters.AddWithValue("@email", Email.Trim());
                    if (Convert.ToInt32(check.ExecuteScalar()) > 0)
                    {
                        transaction.Rollback(); Notice = "Username or email already exists."; OnGet(); return Page();
                    }
                    SqlCommand cmd = new SqlCommand(@"INSERT INTO Wasaeq.[USER](user_id,username,full_name,email,password_hash,account_status,created_at,approved_by_admin_id,approved_at)
                        OUTPUT INSERTED.user_id SELECT ISNULL(MAX(user_id),0)+1,@username,@name,@email,@hash,'Active',GETDATE(),@admin,GETDATE()
                        FROM Wasaeq.[USER] WITH (UPDLOCK,HOLDLOCK)", con2, transaction);
                    cmd.Parameters.AddWithValue("@username", Username.Trim());
                    cmd.Parameters.AddWithValue("@name", FullName.Trim());
                    cmd.Parameters.AddWithValue("@email", Email.Trim());
                    cmd.Parameters.AddWithValue("@hash", hash);
                    cmd.Parameters.AddWithValue("@admin", adminId);
                    int id = Convert.ToInt32(cmd.ExecuteScalar());
                    SqlCommand add = new SqlCommand("INSERT INTO Wasaeq.ADMIN(user_id,department,privilege_level) VALUES(@id,'System Administration','Admin')", con2, transaction);
                    add.Parameters.AddWithValue("@id", id);
                    add.ExecuteNonQuery();
                    transaction.Commit();
                }
                catch { transaction.Rollback(); throw; }
            }
            catch (SqlException ex) { Console.WriteLine(ex.Message); Notice = "Unable to create administrator."; OnGet(); return Page(); }
            finally { con2.Close(); }
            return RedirectToPage();
        }
    }
}
