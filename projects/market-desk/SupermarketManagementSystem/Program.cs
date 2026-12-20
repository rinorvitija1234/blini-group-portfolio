namespace SupermarketManagementSystem;

static class Program
{
    /// <summary>
    ///  The main entry point for the application.
    /// </summary>
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        var db = new AppDb();
        db.Initialize();

        using var login = new LoginForm(db);
        if (login.ShowDialog() == DialogResult.OK && login.Session != null)
        {
            Application.Run(new MainForm(db, login.Session));
        }
    }
}
