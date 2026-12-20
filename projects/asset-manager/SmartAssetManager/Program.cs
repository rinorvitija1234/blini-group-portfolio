namespace SmartAssetManager;

static class Program
{
    [STAThread]
    static void Main(string[] args)
    {
        if (args.Contains("--init-db", StringComparer.OrdinalIgnoreCase))
        {
            DatabaseConnection.EnsureDatabase();
            Console.WriteLine("PortfolioAssetDemo is ready.");
            return;
        }

        ApplicationConfiguration.Initialize();
        Application.Run(new LoginForm());
    }
}
