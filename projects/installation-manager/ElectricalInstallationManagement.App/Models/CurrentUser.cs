namespace ElectricalInstallationManagement.App.Models;

public sealed record CurrentUser(int Id, string Username, string FullName, string RoleName)
{
    public bool IsAdmin => RoleName.Equals("Admin", StringComparison.OrdinalIgnoreCase);
    public bool IsFinance => RoleName.Equals("Financa", StringComparison.OrdinalIgnoreCase);
    public bool IsWorker => RoleName.Equals("Punetor", StringComparison.OrdinalIgnoreCase)
        || RoleName.Equals("Elektricist", StringComparison.OrdinalIgnoreCase);
}
