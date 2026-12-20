namespace StudentSkillsChallenge.Core;

public enum ParticipantType
{
    Individual,
    TeamMember
}

public enum EventType
{
    Individual,
    Team
}

public enum EventCategory
{
    Sportiv,
    Akademik,
    ProblemSolving
}

public sealed class Participant
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public ParticipantType Type { get; set; }
    public bool SingleEventOnly { get; set; }
    public Guid? TeamId { get; set; }
}

public sealed class Team
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
}

public sealed class ChallengeEvent
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public EventCategory Category { get; set; }
    public EventType Type { get; set; }
}

public sealed class Registration
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid EventId { get; set; }
    public Guid CompetitorId { get; set; }
    public EventType CompetitorType { get; set; }
    public int? Rank { get; set; }
    public int Points { get; set; }
    public string Notes { get; set; } = string.Empty;
}

public sealed class ChallengeData
{
    public List<Participant> Participants { get; set; } = [];
    public List<Team> Teams { get; set; } = [];
    public List<ChallengeEvent> Events { get; set; } = [];
    public List<Registration> Registrations { get; set; } = [];
}

public sealed record LeaderboardRow(
    int Position,
    Guid CompetitorId,
    string Name,
    int CompletedEvents,
    int Wins,
    int TotalPoints);

public sealed record RegistrationView(
    Guid Id,
    string EventName,
    string CompetitorName,
    int? Rank,
    int Points,
    string Notes);
