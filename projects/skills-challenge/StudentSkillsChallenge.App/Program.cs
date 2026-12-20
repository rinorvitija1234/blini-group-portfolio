using StudentSkillsChallenge.Core;

namespace StudentSkillsChallenge.App;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        var dataPath = Path.Combine(
            AppContext.BaseDirectory,
            "Data",
            "challenge-data.json");
        var service = new ChallengeService(new JsonDataStore(dataPath));
        Application.Run(new MainForm(service));
    }
}
