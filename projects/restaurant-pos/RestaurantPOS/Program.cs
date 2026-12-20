namespace RestaurantPOS;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        SQLitePCL.Batteries_V2.Init();
        Database.Initialize();
        Application.Run(new LoginForm());
    }
}
