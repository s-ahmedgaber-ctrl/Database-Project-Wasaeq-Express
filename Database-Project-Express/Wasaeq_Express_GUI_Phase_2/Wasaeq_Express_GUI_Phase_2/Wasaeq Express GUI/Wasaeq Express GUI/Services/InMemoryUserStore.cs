namespace Wasaeq_Express_GUI.Services;

/// <summary>Temporary in-memory store with demo accounts (password for all: Test@1234).</summary>
public class InMemoryUserStore : IUserStore
{
    private readonly List<UserRecord> _users = new();
    private readonly object _lock = new();
    private int _nextId = 1;

    public InMemoryUserStore()
    {
        var hash = PasswordHasher.Hash("Test@1234");
        Add("Test Client", "client@test.com", "12345678901234", "Client", "Active", hash);
        Add("Test Courier", "courier@test.com", "22345678901234", "Courier", "Active", hash);
        Add("Test Admin", "admin@test.com", "32345678901234", "Admin", "Active", hash);
        Add("Pending Client", "pending@test.com", "42345678901234", "Client", "Pending", hash);
    }

    private void Add(string name, string email, string nationalId, string role, string status, string hash) =>
        _users.Add(new UserRecord
        {
            UserId = _nextId++, FullName = name, Email = email, NationalId = nationalId,
            Role = role, AccountStatus = status, PasswordHash = hash
        });

    public UserRecord? FindByLogin(string login)
    {
        lock (_lock)
            return _users.FirstOrDefault(u => u.Email.Equals(login, StringComparison.OrdinalIgnoreCase));
    }

    public UserRecord? FindById(int id)
    {
        lock (_lock) return _users.FirstOrDefault(u => u.UserId == id);
    }

    public bool EmailOrNationalIdExists(string email, string nationalId)
    {
        lock (_lock)
            return _users.Any(u => u.Email.Equals(email, StringComparison.OrdinalIgnoreCase) || u.NationalId == nationalId);
    }

    public UserRecord CreateClient(UserRecord user)
    {
        lock (_lock)
        {
            user.UserId = _nextId++;
            user.Role = "Client";
            user.AccountStatus = "Pending";
            _users.Add(user);
            return user;
        }
    }

    public void UpdateProfile(int id, string fullName, string phone, string email)
    {
        lock (_lock)
        {
            var u = _users.First(x => x.UserId == id);
            u.FullName = fullName; u.Phone = phone; u.Email = email;
        }
    }

    public void UpdateAddress(int id, string street, string district, string city)
    {
        lock (_lock)
        {
            var u = _users.First(x => x.UserId == id);
            u.DefaultStreet = street; u.DefaultDistrict = district; u.DefaultCity = city;
        }
    }

    public void SetPassword(int id, string newHash)
    {
        lock (_lock) _users.First(x => x.UserId == id).PasswordHash = newHash;
    }
}
