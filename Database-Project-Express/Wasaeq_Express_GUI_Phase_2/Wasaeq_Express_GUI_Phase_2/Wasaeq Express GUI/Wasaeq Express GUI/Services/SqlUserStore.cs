using System.Data;
using System.Data.Common;

namespace Wasaeq_Express_GUI.Services;

/// <summary>
/// SQL Server implementation of <see cref="IUserStore"/> over the Wasaeq.[USER] /
/// CLIENT / COURIER / ADMIN tables. Every query is parameterized.
/// </summary>
public class SqlUserStore : IUserStore
{
    private readonly IDbConnectionFactory _db;

    public SqlUserStore(IDbConnectionFactory db) => _db = db;

    // Role is derived from which subtype table holds the user_id (IS_A: total + disjoint).
    // Users that are in none of the subtype tables cannot log in, so they are not returned.
    private const string UserSelect = @"
SELECT u.user_id,
       u.full_name,
       u.email,
       ISNULL(u.phone, '')            AS phone,
       u.password_hash,
       ISNULL(u.account_status, 'Pending') AS account_status,
       CASE WHEN a.user_id  IS NOT NULL THEN 'Admin'
            WHEN c.user_id  IS NOT NULL THEN 'Courier'
            WHEN cl.user_id IS NOT NULL THEN 'Client' END AS user_role,
       ISNULL(cl.national_id, '')     AS national_id,
       ISNULL(cl.default_street, '')   AS default_street,
       ISNULL(cl.default_district, '') AS default_district,
       ISNULL(cl.default_city, '')     AS default_city
FROM Wasaeq.[USER] u
LEFT JOIN Wasaeq.ADMIN   a  ON a.user_id  = u.user_id
LEFT JOIN Wasaeq.COURIER c  ON c.user_id  = u.user_id
LEFT JOIN Wasaeq.CLIENT  cl ON cl.user_id = u.user_id";

    public UserRecord? FindByLogin(string emailOrUsername)
    {
        using var conn = _db.Create();
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = UserSelect + @"
WHERE (u.email = @login OR u.username = @login)
  AND (a.user_id IS NOT NULL OR c.user_id IS NOT NULL OR cl.user_id IS NOT NULL)
ORDER BY CASE WHEN u.email = @login THEN 0 ELSE 1 END, u.user_id";
        AddAnsi(cmd, "@login", emailOrUsername);
        return ReadOne(cmd);
    }

    public UserRecord? FindById(int id)
    {
        using var conn = _db.Create();
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = UserSelect + @"
WHERE u.user_id = @id
  AND (a.user_id IS NOT NULL OR c.user_id IS NOT NULL OR cl.user_id IS NOT NULL)";
        Add(cmd, "@id", id);
        return ReadOne(cmd);
    }

    public bool EmailOrNationalIdExists(string email, string nationalId)
    {
        using var conn = _db.Create();
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
SELECT CASE WHEN EXISTS (SELECT 1 FROM Wasaeq.[USER]  WHERE email = @email)
              OR EXISTS (SELECT 1 FROM Wasaeq.CLIENT  WHERE national_id = @nid)
            THEN 1 ELSE 0 END";
        AddAnsi(cmd, "@email", email);
        AddAnsi(cmd, "@nid", nationalId);
        return Convert.ToInt32(cmd.ExecuteScalar()) == 1;
    }

    public UserRecord CreateClient(UserRecord user)
    {
        using var conn = _db.Create();
        conn.Open();
        // Serializable + UPDLOCK/HOLDLOCK: user_id is a plain INT (not IDENTITY), so the next id
        // is computed inside the transaction and two simultaneous sign-ups cannot get the same id.
        using var tx = conn.BeginTransaction(IsolationLevel.Serializable);
        try
        {
            int newId;
            using (var cmd = conn.CreateCommand())
            {
                cmd.Transaction = tx;
                cmd.CommandText = "SELECT ISNULL(MAX(user_id), 0) + 1 FROM Wasaeq.[USER] WITH (UPDLOCK, HOLDLOCK)";
                newId = Convert.ToInt32(cmd.ExecuteScalar());
            }

            // username is NOT NULL in the schema but the sign-up form only asks for an email:
            // use the part before '@', and append the id if that name is already taken.
            var username = user.Email.Split('@')[0];
            if (username.Length == 0) username = "user";
            if (username.Length > 40) username = username[..40];
            using (var cmd = conn.CreateCommand())
            {
                cmd.Transaction = tx;
                cmd.CommandText = "SELECT COUNT(1) FROM Wasaeq.[USER] WHERE username = @u";
                AddAnsi(cmd, "@u", username);
                if (Convert.ToInt32(cmd.ExecuteScalar()) > 0) username += newId;
            }

            using (var cmd = conn.CreateCommand())
            {
                cmd.Transaction = tx;
                cmd.CommandText = @"
INSERT INTO Wasaeq.[USER]
    (user_id, username, full_name, email, password_hash, phone, account_status, created_at)
VALUES
    (@id, @username, @fullName, @email, @hash, @phone, 'Pending', GETDATE())";
                Add(cmd, "@id", newId);
                AddAnsi(cmd, "@username", username);
                Add(cmd, "@fullName", user.FullName);
                AddAnsi(cmd, "@email", user.Email);
                AddAnsi(cmd, "@hash", user.PasswordHash);
                Add(cmd, "@phone", string.IsNullOrWhiteSpace(user.Phone) ? null : user.Phone);
                cmd.ExecuteNonQuery();
            }

            using (var cmd = conn.CreateCommand())
            {
                cmd.Transaction = tx;
                cmd.CommandText = "INSERT INTO Wasaeq.CLIENT (user_id, national_id) VALUES (@id, @nid)";
                Add(cmd, "@id", newId);
                AddAnsi(cmd, "@nid", user.NationalId);
                cmd.ExecuteNonQuery();
            }

            tx.Commit();
            user.UserId = newId;
            user.Role = "Client";
            user.AccountStatus = "Pending";
            return user;
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    public void UpdateProfile(int id, string fullName, string phone, string email)
    {
        using var conn = _db.Create();
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
UPDATE Wasaeq.[USER]
SET full_name = @fullName, phone = @phone, email = @email
WHERE user_id = @id";
        Add(cmd, "@fullName", fullName);
        Add(cmd, "@phone", string.IsNullOrWhiteSpace(phone) ? null : phone);
        AddAnsi(cmd, "@email", email);
        Add(cmd, "@id", id);
        cmd.ExecuteNonQuery();
    }

    public void SetPassword(int id, string newHash)
    {
        using var conn = _db.Create();
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "UPDATE Wasaeq.[USER] SET password_hash = @hash WHERE user_id = @id";
        AddAnsi(cmd, "@hash", newHash);
        Add(cmd, "@id", id);
        cmd.ExecuteNonQuery();
    }

    public void UpdateAddress(int id, string street, string district, string city)
    {
        using var conn = _db.Create();
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
UPDATE Wasaeq.CLIENT
SET default_street = @street, default_district = @district, default_city = @city
WHERE user_id = @id";
        Add(cmd, "@street", street);
        Add(cmd, "@district", district);
        Add(cmd, "@city", city);
        Add(cmd, "@id", id);
        cmd.ExecuteNonQuery();
    }

    // ---------- helpers ----------

    private static UserRecord? ReadOne(DbCommand cmd)
    {
        using var r = cmd.ExecuteReader();
        if (!r.Read()) return null;
        return new UserRecord
        {
            UserId = r.GetInt32(r.GetOrdinal("user_id")),
            FullName = r.GetString(r.GetOrdinal("full_name")),
            Email = r.GetString(r.GetOrdinal("email")),
            Phone = r.GetString(r.GetOrdinal("phone")),
            PasswordHash = r.GetString(r.GetOrdinal("password_hash")),
            AccountStatus = r.GetString(r.GetOrdinal("account_status")),
            Role = r.GetString(r.GetOrdinal("user_role")),
            NationalId = r.GetString(r.GetOrdinal("national_id")),
            DefaultStreet = r.GetString(r.GetOrdinal("default_street")),
            DefaultDistrict = r.GetString(r.GetOrdinal("default_district")),
            DefaultCity = r.GetString(r.GetOrdinal("default_city"))
        };
    }

    private static void Add(DbCommand cmd, string name, object? value)
    {
        var p = cmd.CreateParameter();
        p.ParameterName = name;
        p.Value = value ?? DBNull.Value;
        cmd.Parameters.Add(p);
    }

    /// <summary>VARCHAR parameter (matches the VARCHAR columns, so the unique indexes are used).</summary>
    private static void AddAnsi(DbCommand cmd, string name, string value)
    {
        var p = cmd.CreateParameter();
        p.ParameterName = name;
        p.DbType = DbType.AnsiString;
        p.Value = value;
        cmd.Parameters.Add(p);
    }
}
