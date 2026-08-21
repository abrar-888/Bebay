using Microsoft.Data.SqlClient;
using System.Data;

namespace EbaySystem.Core.Data;

/// <summary>
/// Central Database Connection and SQL Command Helper for ADO.NET operations.
/// </summary>
public static class Db
{
    // Default connection string targets Docker SQL Server / Azure SQL Edge / Local SQL Server
    public static string ConnectionString { get; set; } =
        "Server=localhost,1433;Database=EbayDb;User Id=sa;Password=Ebay!Pass123;TrustServerCertificate=True;Encrypt=False;Connect Timeout=15;";

    /// <summary>
    /// Creates and returns an unopened SqlConnection.
    /// </summary>
    public static SqlConnection CreateConnection()
    {
        return new SqlConnection(ConnectionString);
    }

    /// <summary>
    /// Creates and asynchronously opens a SqlConnection.
    /// </summary>
    public static async Task<SqlConnection> OpenConnectionAsync()
    {
        var connection = CreateConnection();
        await connection.OpenAsync();
        return connection;
    }

    /// <summary>
    /// Creates and synchronously opens a SqlConnection.
    /// </summary>
    public static SqlConnection OpenConnection()
    {
        var connection = CreateConnection();
        connection.Open();
        return connection;
    }

    /// <summary>
    /// Tests database connectivity.
    /// </summary>
    public static async Task<(bool Success, string Message)> TestConnectionAsync()
    {
        try
        {
            using var conn = await OpenConnectionAsync();
            using var cmd = new SqlCommand("SELECT @@VERSION;", conn);
            var version = (string?)await cmd.ExecuteScalarAsync();
            return (true, $"Connected successfully: {version?.Split('\n')[0]}");
        }
        catch (Exception ex)
        {
            return (false, $"Database connection failed: {ex.Message}");
        }
    }

    /// <summary>
    /// Helper to add a parameter with DBNull support.
    /// </summary>
    public static void AddParameter(SqlCommand cmd, string name, object? value, SqlDbType? dbType = null)
    {
        var param = dbType.HasValue ? cmd.Parameters.Add(name, dbType.Value) : cmd.Parameters.AddWithValue(name, value ?? DBNull.Value);
        if (value == null)
        {
            param.Value = DBNull.Value;
        }
        else
        {
            param.Value = value;
        }
    }
}
