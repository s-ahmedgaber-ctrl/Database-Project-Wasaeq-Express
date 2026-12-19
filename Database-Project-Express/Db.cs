using System.Data;
using Microsoft.Data.SqlClient;

namespace WasaeqExpress.Data;

public sealed class Database
{
    private readonly string _connectionString;

    public Database(IConfiguration configuration, string name = "DefaultConnection")
    {
        _connectionString = configuration.GetConnectionString(name)
            ?? throw new InvalidOperationException($"Missing connection string '{name}'.");
    }

    public SqlConnection CreateConnection() => new(_connectionString);

    public async Task<int> ExecuteAsync(string sql, Action<SqlParameterCollection>? setParams = null)
    {
        await using var conn = CreateConnection();
        await conn.OpenAsync();
        await using var cmd = new SqlCommand(sql, conn);
        setParams?.Invoke(cmd.Parameters);
        return await cmd.ExecuteNonQueryAsync();
    }

    public async Task<DataTable> QueryAsync(string sql, Action<SqlParameterCollection>? setParams = null)
    {
        await using var conn = CreateConnection();
        await conn.OpenAsync();
        await using var cmd = new SqlCommand(sql, conn);
        setParams?.Invoke(cmd.Parameters);
        using var reader = await cmd.ExecuteReaderAsync();
        var dt = new DataTable();
        dt.Load(reader);
        return dt;
    }
}