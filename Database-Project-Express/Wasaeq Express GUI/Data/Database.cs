using System.Data;
using Microsoft.Data.SqlClient;

namespace Wasaeq_Express_GUI.Data
{
    /// <summary>
    /// Shared helper every page uses to reach SQL Server.
    /// Always pass user input as parameters (@name), never by joining strings into the SQL.
    ///
    /// Example:
    ///   var rows = Database.Query(
    ///       "SELECT * FROM Wasaeq.SERVICE_REQUEST WHERE client_user_id = @id",
    ///       Database.P("@id", clientId));
    /// </summary>
    public static class Database
    {
        /// <summary>Set once in Program.cs from appsettings.json ("WasaeqDb").</summary>
        public static string ConnectionString { get; set; } = "";

        private static SqlConnection Open()
        {
            if (string.IsNullOrWhiteSpace(ConnectionString))
                throw new InvalidOperationException("The connection string 'WasaeqDb' is missing from appsettings.json.");
            var connection = new SqlConnection(ConnectionString);
            connection.Open();
            return connection;
        }

        /// <summary>Makes a parameter; null becomes SQL NULL.</summary>
        public static SqlParameter P(string name, object? value) => new SqlParameter(name, value ?? DBNull.Value);

        /// <summary>SELECT: returns the rows.</summary>
        public static DataTable Query(string sql, params SqlParameter[] parameters)
        {
            using var connection = Open();
            using var command = new SqlCommand(sql, connection);
            command.Parameters.AddRange(parameters);
            using var reader = command.ExecuteReader();
            var table = new DataTable();
            table.Load(reader);
            return table;
        }

        /// <summary>INSERT / UPDATE / DELETE: returns how many rows changed.</summary>
        public static int Execute(string sql, params SqlParameter[] parameters)
        {
            using var connection = Open();
            using var command = new SqlCommand(sql, connection);
            command.Parameters.AddRange(parameters);
            return command.ExecuteNonQuery();
        }

        /// <summary>One value, e.g. SELECT COUNT(*). Returns null if there is no value.</summary>
        public static object? Scalar(string sql, params SqlParameter[] parameters)
        {
            using var connection = Open();
            using var command = new SqlCommand(sql, connection);
            command.Parameters.AddRange(parameters);
            var value = command.ExecuteScalar();
            return value == DBNull.Value ? null : value;
        }

        /// <summary>
        /// Several statements that must all succeed or all be undone
        /// (e.g. a new request + its attachments + its first status log).
        /// </summary>
        public static void Transaction(Action<SqlConnection, SqlTransaction> work)
        {
            using var connection = Open();
            using var transaction = connection.BeginTransaction();
            try
            {
                work(connection, transaction);
                transaction.Commit();
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
        }
    }
}
