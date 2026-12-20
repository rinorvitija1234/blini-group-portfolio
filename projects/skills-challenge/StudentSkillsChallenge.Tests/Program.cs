using StudentSkillsChallenge.Core;

var tests = new List<(string Name, Action Test)>
{
    ("T01 - Shto individ valid", AddValidIndividual),
    ("T02 - Refuzo emër bosh", RejectBlankName),
    ("T03 - Refuzo pjesëmarrës duplikat", RejectDuplicateParticipant),
    ("T04 - Kufiri prej katër ekipesh", EnforceFourTeams),
    ("T05 - Kufiri prej pesë anëtarësh", EnforceFiveTeamMembers),
    ("T06 - Anëtari nuk hyn në dy ekipe", RejectSecondTeam),
    ("T07 - Kufiri prej pesë aktivitetesh", EnforceFiveEvents),
    ("T08 - Refuzo llojin e gabuar të konkurrentit", RejectWrongCompetitor),
    ("T09 - Kufizo pjesëmarrësin në një aktivitet", EnforceSingleEvent),
    ("T10 - Llogarit pikët sipas pozitës", CalculatePoints),
    ("T11 - Rendit sipas pikëve", OrderLeaderboard),
    ("T12 - Eksporto renditjen CSV", ExportCsv)
};

var passed = 0;
foreach (var (name, test) in tests)
{
    try
    {
        test();
        passed++;
        Console.WriteLine($"PASS | {name}");
    }
    catch (Exception exception)
    {
        Console.WriteLine($"FAIL | {name} | {exception.Message}");
    }
}

Console.WriteLine();
Console.WriteLine($"Rezultati: {passed}/{tests.Count} teste kaluan.");
return passed == tests.Count ? 0 : 1;

static ChallengeService Service() => new(new MemoryDataStore());

static void AddValidIndividual()
{
    var service = Service();
    service.AddParticipant("Arta Berisha", ParticipantType.Individual);
    Equal(1, service.Participants.Count);
}

static void RejectBlankName()
{
    var service = Service();
    Throws(() => service.AddParticipant(" ", ParticipantType.Individual));
}

static void RejectDuplicateParticipant()
{
    var service = Service();
    service.AddParticipant("Arta Berisha", ParticipantType.Individual);
    Throws(() => service.AddParticipant("arta berisha", ParticipantType.Individual));
}

static void EnforceFourTeams()
{
    var service = Service();
    foreach (var name in new[] { "Alpha", "Beta", "Gamma", "Delta" })
    {
        service.AddTeam(name);
    }
    Throws(() => service.AddTeam("Epsilon"));
}

static void EnforceFiveTeamMembers()
{
    var service = Service();
    var team = service.AddTeam("Alpha");
    for (var index = 1; index <= 5; index++)
    {
        var member = service.AddParticipant($"Anëtar {index}", ParticipantType.TeamMember);
        service.AssignMember(member, team);
    }
    var extra = service.AddParticipant("Anëtar Shtesë", ParticipantType.TeamMember);
    Throws(() => service.AssignMember(extra, team));
}

static void RejectSecondTeam()
{
    var service = Service();
    var alpha = service.AddTeam("Alpha");
    var beta = service.AddTeam("Beta");
    var member = service.AddParticipant("Dren Gashi", ParticipantType.TeamMember);
    service.AssignMember(member, alpha);
    Throws(() => service.AssignMember(member, beta));
}

static void EnforceFiveEvents()
{
    var service = Service();
    for (var index = 1; index <= 5; index++)
    {
        service.AddEvent($"Aktiviteti {index}", EventCategory.Sportiv, EventType.Individual);
    }
    Throws(() => service.AddEvent("Aktiviteti 6", EventCategory.Akademik, EventType.Team));
}

static void RejectWrongCompetitor()
{
    var service = Service();
    var team = service.AddTeam("Alpha");
    var challengeEvent = service.AddEvent(
        "Kuiz",
        EventCategory.Akademik,
        EventType.Individual);
    Throws(() => service.RegisterCompetitor(challengeEvent, team));
}

static void EnforceSingleEvent()
{
    var service = Service();
    var participant = service.AddParticipant(
        "Lira Hoxha",
        ParticipantType.Individual,
        true);
    var first = service.AddEvent("Kuiz", EventCategory.Akademik, EventType.Individual);
    var second = service.AddEvent("Vrapim", EventCategory.Sportiv, EventType.Individual);
    service.RegisterCompetitor(first, participant);
    Throws(() => service.RegisterCompetitor(second, participant));
}

static void CalculatePoints()
{
    var service = Service();
    var participant = service.AddParticipant("Lira Hoxha", ParticipantType.Individual);
    var challengeEvent = service.AddEvent(
        "Kuiz",
        EventCategory.Akademik,
        EventType.Individual);
    var registration = service.RegisterCompetitor(challengeEvent, participant);
    Equal(10, service.RecordResult(registration, 1, ""));
    Equal(2, service.RecordResult(registration, 5, ""));
    Equal(1, service.RecordResult(registration, 9, ""));
}

static void OrderLeaderboard()
{
    var service = Service();
    var arta = service.AddParticipant("Arta", ParticipantType.Individual);
    var besa = service.AddParticipant("Besa", ParticipantType.Individual);
    var challengeEvent = service.AddEvent(
        "Kuiz",
        EventCategory.Akademik,
        EventType.Individual);
    var artaRegistration = service.RegisterCompetitor(challengeEvent, arta);
    var besaRegistration = service.RegisterCompetitor(challengeEvent, besa);
    service.RecordResult(artaRegistration, 2, "");
    service.RecordResult(besaRegistration, 1, "");
    Equal("Besa", service.GetLeaderboard(EventType.Individual)[0].Name);
}

static void ExportCsv()
{
    var service = Service();
    var path = Path.Combine(Path.GetTempPath(), $"ranking-{Guid.NewGuid()}.csv");
    try
    {
        service.ExportLeaderboards(path);
        True(File.Exists(path));
        True(File.ReadAllText(path).Contains("RENDITJA INDIVIDUALE"));
    }
    finally
    {
        File.Delete(path);
    }
}

static void Throws(Action action)
{
    try
    {
        action();
    }
    catch (ChallengeException)
    {
        return;
    }
    throw new Exception("Pritej ChallengeException.");
}

static void Equal<T>(T expected, T actual)
{
    if (!EqualityComparer<T>.Default.Equals(expected, actual))
    {
        throw new Exception($"Pritej '{expected}', u mor '{actual}'.");
    }
}

static void True(bool condition)
{
    if (!condition)
    {
        throw new Exception("Kushti pritej të ishte i vërtetë.");
    }
}
