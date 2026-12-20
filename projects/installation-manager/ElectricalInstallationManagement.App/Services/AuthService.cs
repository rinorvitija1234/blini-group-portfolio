using ElectricalInstallationManagement.App.Data;
using ElectricalInstallationManagement.App.Models;

namespace ElectricalInstallationManagement.App.Services;

public sealed class AuthService
{
    private readonly SqlDatabase _database;

    public AuthService(SqlDatabase database)
    {
        _database = database;
    }

    public async Task<CurrentUser?> LoginAsync(string username, string password)
    {
        const string sql = """
            SELECT TOP 1 u.UserId, u.Username, COALESCE(e.FullName, u.Username) AS FullName, r.RoleName
            FROM Users u
            INNER JOIN Roles r ON r.RoleId = u.RoleId
            LEFT JOIN Employees e ON e.EmployeeId = u.EmployeeId
            WHERE u.Username = @username AND u.PasswordHash = @passwordHash AND u.IsActive = 1
            """;

        var table = await _database.QueryAsync(
            sql,
            SqlDatabase.Param("@username", username),
            SqlDatabase.Param("@passwordHash", PasswordService.Sha256(password)));

        if (table.Rows.Count == 0)
        {
            return null;
        }

        var row = table.Rows[0];
        return new CurrentUser(
            Convert.ToInt32(row["UserId"]),
            Convert.ToString(row["Username"]) ?? "",
            Convert.ToString(row["FullName"]) ?? "",
            Convert.ToString(row["RoleName"]) ?? "");
    }
}
