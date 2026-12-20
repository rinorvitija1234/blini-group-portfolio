namespace ElectricalInstallationManagement.App;

public static class AppSettings
{
    public const string ApplicationName = "Electrical Installation Management System";

    public static string ConnectionString =>
        Environment.GetEnvironmentVariable("EIMS_CONNECTION_STRING")
        ?? "Server=(localdb)\\MSSQLLocalDB;Database=PortfolioElectricalDemo;Trusted_Connection=True;TrustServerCertificate=True;";
}
