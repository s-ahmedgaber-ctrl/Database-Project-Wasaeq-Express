namespace Wasaeq_Express_GUI.Services;

public class UserRecord
{
    public int UserId { get; set; }
    public string FullName { get; set; } = "";
    public string Email { get; set; } = "";
    public string Phone { get; set; } = "";
    public string NationalId { get; set; } = "";
    public string DefaultStreet { get; set; } = "";
    public string DefaultDistrict { get; set; } = "";
    public string DefaultCity { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    /// <summary>Pending / Active / Suspended / Rejected (agree on these values with the team).</summary>
    public string AccountStatus { get; set; } = "Pending";
    /// <summary>Client / Courier / Admin</summary>
    public string Role { get; set; } = "Client";
}

/// <summary>
/// Data-access contract for accounts. Currently implemented in memory;
/// a SQL Server implementation can replace it in Program.cs without touching the pages.
/// </summary>
public interface IUserStore
{
    UserRecord? FindByLogin(string emailOrUsername);
    UserRecord? FindById(int id);
    bool EmailOrNationalIdExists(string email, string nationalId);
    UserRecord CreateClient(UserRecord user);
    void UpdateProfile(int id, string fullName, string phone, string email);
    void SetPassword(int id, string newHash);
    /// <summary>Saves the client's default delivery address (CLIENT.default_street/district/city).</summary>
    void UpdateAddress(int id, string street, string district, string city);
}
