using System.Data;
using Microsoft.Data.SqlClient;

namespace ElectricalInstallationManagement.App.Data;

public sealed class SqlDatabase
{
    private readonly string _connectionString;

    public SqlDatabase(string connectionString)
    {
        _connectionString = connectionString;
    }

    public async Task<DataTable> QueryAsync(string sql, params SqlParameter[] parameters)
    {
        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.AddRange(parameters);
        await connection.OpenAsync();

        var table = new DataTable();
        await using var reader = await command.ExecuteReaderAsync();
        table.Load(reader);
        return table;
    }

    public async Task<int> ExecuteAsync(string sql, params SqlParameter[] parameters)
    {
        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.AddRange(parameters);
        await connection.OpenAsync();
        return await command.ExecuteNonQueryAsync();
    }

    public static SqlParameter Param(string name, object? value) =>
        new(name, value ?? DBNull.Value);
}
