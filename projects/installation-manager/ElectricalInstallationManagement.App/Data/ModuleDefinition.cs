using System.Data;

namespace ElectricalInstallationManagement.App.Data;

public sealed record FieldDefinition(
    string Name,
    string Label,
    SqlDbType Type,
    bool Required = false,
    string? LookupSql = null);

public sealed record ModuleDefinition(
    string Key,
    string Title,
    string TableName,
    string IdColumn,
    string ListSql,
    IReadOnlyList<FieldDefinition> Fields,
    string[] AllowedRoles);
