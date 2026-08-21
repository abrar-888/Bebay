using EbaySystem.Core.Models;
using Microsoft.Data.SqlClient;
using System.Data;

namespace EbaySystem.Core.Data;

public class UserRepository
{
    public async Task<User?> GetByIdAsync(int userId, SqlConnection? externalConn = null, SqlTransaction? transaction = null)
    {
        const string sql = @"
            SELECT UserId, Username, Email, PasswordHash, PasswordSalt, Role, Balance, IsActive, CreatedAt
            FROM dbo.Users
            WHERE UserId = @UserId;";

        bool disposeConn = externalConn == null;
        var conn = externalConn ?? await Db.OpenConnectionAsync();

        try
        {
            using var cmd = new SqlCommand(sql, conn, transaction);
            cmd.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;

            using var reader = await cmd.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                return MapUser(reader);
            }
            return null;
        }
        finally
        {
            if (disposeConn) await conn.DisposeAsync();
        }
    }

    public async Task<User?> GetByUsernameAsync(string username)
    {
        const string sql = @"
            SELECT UserId, Username, Email, PasswordHash, PasswordSalt, Role, Balance, IsActive, CreatedAt
            FROM dbo.Users
            WHERE Username = @Username;";

        using var conn = await Db.OpenConnectionAsync();
        using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.Add("@Username", SqlDbType.NVarChar, 50).Value = username.Trim();

        using var reader = await cmd.ExecuteReaderAsync();
        if (await reader.ReadAsync())
        {
            return MapUser(reader);
        }
        return null;
    }

    public async Task<List<User>> GetAllAsync()
    {
        const string sql = @"
            SELECT UserId, Username, Email, PasswordHash, PasswordSalt, Role, Balance, IsActive, CreatedAt
            FROM dbo.Users
            ORDER BY UserId ASC;";

        var list = new List<User>();
        using var conn = await Db.OpenConnectionAsync();
        using var cmd = new SqlCommand(sql, conn);
        using var reader = await cmd.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            list.Add(MapUser(reader));
        }

        return list;
    }

    public async Task<int> InsertAsync(User user)
    {
        const string sql = @"
            INSERT INTO dbo.Users (Username, Email, PasswordHash, PasswordSalt, Role, Balance, IsActive, CreatedAt)
            OUTPUT INSERTED.UserId
            VALUES (@Username, @Email, @PasswordHash, @PasswordSalt, @Role, @Balance, @IsActive, @CreatedAt);";

        using var conn = await Db.OpenConnectionAsync();
        using var cmd = new SqlCommand(sql, conn);

        cmd.Parameters.Add("@Username", SqlDbType.NVarChar, 50).Value = user.Username.Trim();
        cmd.Parameters.Add("@Email", SqlDbType.NVarChar, 100).Value = user.Email.Trim();
        cmd.Parameters.Add("@PasswordHash", SqlDbType.NVarChar, 200).Value = user.PasswordHash;
        cmd.Parameters.Add("@PasswordSalt", SqlDbType.NVarChar, 100).Value = user.PasswordSalt;
        cmd.Parameters.Add("@Role", SqlDbType.NVarChar, 20).Value = user.Role.ToString();
        cmd.Parameters.Add("@Balance", SqlDbType.Decimal).Value = user.Balance;
        cmd.Parameters.Add("@IsActive", SqlDbType.Bit).Value = user.IsActive;
        cmd.Parameters.Add("@CreatedAt", SqlDbType.DateTime2).Value = user.CreatedAt;

        var insertedId = (int)(await cmd.ExecuteScalarAsync() ?? 0);
        user.UserId = insertedId;
        return insertedId;
    }

    public async Task<bool> UpdateActiveStatusAsync(int userId, bool isActive)
    {
        const string sql = @"
            UPDATE dbo.Users
            SET IsActive = @IsActive
            WHERE UserId = @UserId;";

        using var conn = await Db.OpenConnectionAsync();
        using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.Add("@IsActive", SqlDbType.Bit).Value = isActive;
        cmd.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;

        int rows = await cmd.ExecuteNonQueryAsync();
        return rows > 0;
    }

    public async Task<bool> UpdateRoleAsync(int userId, UserRole newRole)
    {
        const string sql = @"
            UPDATE dbo.Users
            SET Role = @Role
            WHERE UserId = @UserId;";

        using var conn = await Db.OpenConnectionAsync();
        using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.Add("@Role", SqlDbType.NVarChar, 20).Value = newRole.ToString();
        cmd.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;

        int rows = await cmd.ExecuteNonQueryAsync();
        return rows > 0;
    }

    public async Task<bool> DeleteAsync(int userId)
    {
        const string sql = @"
            DELETE FROM dbo.Users
            WHERE UserId = @UserId;";

        using var conn = await Db.OpenConnectionAsync();
        using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;

        int rows = await cmd.ExecuteNonQueryAsync();
        return rows > 0;
    }

    public async Task<bool> UpdateBalanceAsync(int userId, decimal newBalance, SqlConnection conn, SqlTransaction transaction)
    {
        const string sql = @"
            UPDATE dbo.Users
            SET Balance = @Balance
            WHERE UserId = @UserId;";

        using var cmd = new SqlCommand(sql, conn, transaction);
        cmd.Parameters.Add("@Balance", SqlDbType.Decimal).Value = newBalance;
        cmd.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;

        int rows = await cmd.ExecuteNonQueryAsync();
        return rows > 0;
    }

    public async Task<bool> AddBalanceAsync(int userId, decimal amount)
    {
        const string sql = @"
            UPDATE dbo.Users
            SET Balance = Balance + @Amount
            WHERE UserId = @UserId AND IsActive = 1;";

        using var conn = await Db.OpenConnectionAsync();
        using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.Add("@Amount", SqlDbType.Decimal).Value = amount;
        cmd.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;

        int rows = await cmd.ExecuteNonQueryAsync();
        return rows > 0;
    }

    private static User MapUser(SqlDataReader reader)
    {
        return new User
        {
            UserId = reader.GetInt32(reader.GetOrdinal("UserId")),
            Username = reader.GetString(reader.GetOrdinal("Username")),
            Email = reader.GetString(reader.GetOrdinal("Email")),
            PasswordHash = reader.GetString(reader.GetOrdinal("PasswordHash")),
            PasswordSalt = reader.GetString(reader.GetOrdinal("PasswordSalt")),
            Role = Enum.Parse<UserRole>(reader.GetString(reader.GetOrdinal("Role")), true),
            Balance = reader.GetDecimal(reader.GetOrdinal("Balance")),
            IsActive = reader.GetBoolean(reader.GetOrdinal("IsActive")),
            CreatedAt = reader.GetDateTime(reader.GetOrdinal("CreatedAt"))
        };
    }
}
