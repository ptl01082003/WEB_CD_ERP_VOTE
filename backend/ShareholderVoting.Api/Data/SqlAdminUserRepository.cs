using Dapper;
using Microsoft.Data.SqlClient;
using ShareholderVoting.Api.Models;

namespace ShareholderVoting.Api.Data;

public sealed class SqlAdminUserRepository : IAdminUserRepository
{
    private readonly string _connectionString;

    public SqlAdminUserRepository(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("VotingDb") ?? string.Empty;
    }

    public AdminUser? FindByUsername(string username)
    {
        if (string.IsNullOrWhiteSpace(_connectionString))
        {
            return null;
        }

        const string sql = """
            SELECT TOP 1
                AdminUserId,
                Username,
                PasswordHash,
                DisplayName,
                RoleCode,
                IsActive
            FROM voting.AdminUsers
            WHERE Username = @Username
            """;

        using var connection = new SqlConnection(_connectionString);
        return connection.QueryFirstOrDefault<AdminUser>(sql, new { Username = username });
    }

    public IReadOnlyList<AdminUser> GetAll()
    {
        if (string.IsNullOrWhiteSpace(_connectionString))
        {
            return [];
        }

        const string sql = """
            SELECT
                AdminUserId,
                Username,
                PasswordHash,
                DisplayName,
                RoleCode,
                IsActive
            FROM voting.AdminUsers
            ORDER BY Username
            """;

        using var connection = new SqlConnection(_connectionString);
        return connection.Query<AdminUser>(sql).ToList();
    }

    public void Upsert(AdminUser user)
    {
        if (string.IsNullOrWhiteSpace(_connectionString))
        {
            return;
        }

        const string sql = """
            IF EXISTS (SELECT 1 FROM voting.AdminUsers WHERE Username = @Username)
            BEGIN
                UPDATE voting.AdminUsers
                SET PasswordHash = @PasswordHash,
                    DisplayName = @DisplayName,
                    RoleCode = @RoleCode,
                    IsActive = @IsActive
                WHERE Username = @Username
            END
            ELSE
            BEGIN
                INSERT INTO voting.AdminUsers
                (
                    AdminUserId, Username, PasswordHash, DisplayName, RoleCode, IsActive
                )
                VALUES
                (
                    @AdminUserId, @Username, @PasswordHash, @DisplayName, @RoleCode, @IsActive
                )
            END
            """;

        using var connection = new SqlConnection(_connectionString);
        connection.Execute(sql, user);
    }
}
