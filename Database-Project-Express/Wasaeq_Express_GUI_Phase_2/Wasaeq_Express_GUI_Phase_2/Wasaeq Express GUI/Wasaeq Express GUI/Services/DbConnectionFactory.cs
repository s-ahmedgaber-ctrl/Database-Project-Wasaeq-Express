using System.Data.Common;
using Microsoft.Data.SqlClient;

namespace Wasaeq_Express_GUI.Services;

/// <summary>
/// Creates SQL Server connections. All data-access classes take this interface, so the
/// shared Database.cs helper (Mariam) can later be plugged in by changing only this class.
/// </summary>
public interface IDbConnectionFactory
{
    DbConnection Create();
}

public sealed class SqlConnectionFactory : IDbConnectionFactory
{
    private readonly string _connectionString;

    public SqlConnectionFactory(string connectionString) => _connectionString = connectionString;

    public DbConnection Create() => new SqlConnection(_connectionString);
}
