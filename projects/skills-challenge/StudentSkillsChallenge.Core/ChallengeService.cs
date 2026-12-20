using System.Globalization;
using System.Text;

namespace StudentSkillsChallenge.Core;

public sealed class ChallengeException(string message) : Exception(message);

public sealed class ChallengeService
{
    public const int MaximumTeams = 4;
    public const int MaximumTeamMembers = 5;
    public const int MaximumIndividuals = 20;
    public const int MaximumEvents = 5;

    private static readonly IReadOnlyDictionary<int, int> PointsByRank =
        new Dictionary<int, int>
        {
            [1] = 10,
            [2] = 8,
            [3] = 6,
            [4] = 4,
            [5] = 2
        };

    private readonly IDataStore _store;
    private readonly ChallengeData _data;

    public ChallengeService(IDataStore store)
    {
        _store = store;
        _data = store.Load();
    }

    public IReadOnlyList<Participant> Participants =>
        _data.Participants.OrderBy(item => item.Name).ToList();

    public IReadOnlyList<Team> Teams =>
        _data.Teams.OrderBy(item => item.Name).ToList();

    public IReadOnlyList<ChallengeEvent> Events =>
        _data.Events.ToList();

    public Guid AddParticipant(
        string name,
        ParticipantType type,
        bool singleEventOnly = false)
    {
        name = ValidateName(name, "pjesëmarrësit");
        EnsureUniqueName(_data.Participants.Select(item => item.Name), name, "pjesëmarrës");

        if (type == ParticipantType.Individual &&
            _data.Participants.Count(item => item.Type == ParticipantType.Individual)
            >= MaximumIndividuals)
        {
            throw new ChallengeException("Janë regjistruar maksimumi 20 individë.");
        }

        var participant = new Participant
        {
            Name = name,
            Type = type,
            SingleEventOnly = singleEventOnly
        };
        _data.Participants.Add(participant);
        Save();
        return participant.Id;
    }

    public void DeleteParticipant(Guid participantId)
    {
        _data.Participants.RemoveAll(item => item.Id == participantId);
        _data.Registrations.RemoveAll(
            item => item.CompetitorType == EventType.Individual &&
                    item.CompetitorId == participantId);
        Save();
    }

    public Guid AddTeam(string name)
    {
        name = ValidateName(name, "ekipit");
        EnsureUniqueName(_data.Teams.Select(item => item.Name), name, "ekip");
        if (_data.Teams.Count >= MaximumTeams)
        {
            throw new ChallengeException("Mund të krijohen maksimumi 4 ekipe.");
        }

        var team = new Team { Name = name };
        _data.Teams.Add(team);
        Save();
        return team.Id;
    }

    public void DeleteTeam(Guid teamId)
    {
        foreach (var participant in _data.Participants.Where(item => item.TeamId == teamId))
        {
            participant.TeamId = null;
        }

        _data.Teams.RemoveAll(item => item.Id == teamId);
        _data.Registrations.RemoveAll(
            item => item.CompetitorType == EventType.Team &&
                    item.CompetitorId == teamId);
        Save();
    }

    public void AssignMember(Guid participantId, Guid teamId)
    {
        var participant = FindParticipant(participantId);
        var team = FindTeam(teamId);

        if (participant.Type != ParticipantType.TeamMember)
        {
            throw new ChallengeException("Vetëm anëtarët e ekipit mund të caktohen në ekip.");
        }

        if (participant.TeamId is not null)
        {
            throw new ChallengeException("Ky pjesëmarrës është tashmë në një ekip.");
        }

        if (_data.Participants.Count(item => item.TeamId == team.Id) >= MaximumTeamMembers)
        {
            throw new ChallengeException("Ekipi ka maksimumin prej 5 anëtarësh.");
        }

        participant.TeamId = team.Id;
        Save();
    }

    public Guid AddEvent(string name, EventCategory category, EventType type)
    {
        name = ValidateName(name, "aktivitetit");
        EnsureUniqueName(_data.Events.Select(item => item.Name), name, "aktivitet");
        if (_data.Events.Count >= MaximumEvents)
        {
            throw new ChallengeException("Mund të krijohen maksimumi 5 aktivitete.");
        }

        var challengeEvent = new ChallengeEvent
        {
            Name = name,
            Category = category,
            Type = type
        };
        _data.Events.Add(challengeEvent);
        Save();
        return challengeEvent.Id;
    }

    public void DeleteEvent(Guid eventId)
    {
        _data.Events.RemoveAll(item => item.Id == eventId);
        _data.Registrations.RemoveAll(item => item.EventId == eventId);
        Save();
    }

    public Guid RegisterCompetitor(Guid eventId, Guid competitorId)
    {
        var challengeEvent = FindEvent(eventId);

        if (_data.Registrations.Any(
                item => item.EventId == eventId &&
                        item.CompetitorId == competitorId))
        {
            throw new ChallengeException("Konkurrenti është regjistruar në këtë aktivitet.");
        }

        if (challengeEvent.Type == EventType.Individual)
        {
            var participant = FindParticipant(competitorId);
            if (participant.Type != ParticipantType.Individual)
            {
                throw new ChallengeException(
                    "Vetëm konkurrentët individualë lejohen në këtë aktivitet.");
            }

            if (participant.SingleEventOnly &&
                _data.Registrations.Any(
                    item => item.CompetitorType == EventType.Individual &&
                            item.CompetitorId == participant.Id))
            {
                throw new ChallengeException(
                    "Ky pjesëmarrës është regjistruar vetëm për një aktivitet.");
            }
        }
        else
        {
            FindTeam(competitorId);
        }

        var registration = new Registration
        {
            EventId = eventId,
            CompetitorId = competitorId,
            CompetitorType = challengeEvent.Type
        };
        _data.Registrations.Add(registration);
        Save();
        return registration.Id;
    }

    public void DeleteRegistration(Guid registrationId)
    {
        _data.Registrations.RemoveAll(item => item.Id == registrationId);
        Save();
    }

    public int RecordResult(Guid registrationId, int rank, string notes)
    {
        if (rank <= 0)
        {
            throw new ChallengeException("Pozita duhet të jetë më e madhe se zero.");
        }

        var registration = _data.Registrations.SingleOrDefault(
            item => item.Id == registrationId)
            ?? throw new ChallengeException("Regjistrimi nuk u gjet.");

        registration.Rank = rank;
        registration.Points = PointsByRank.GetValueOrDefault(rank, 1);
        registration.Notes = notes.Trim();
        Save();
        return registration.Points;
    }

    public IReadOnlyList<RegistrationView> GetRegistrations(Guid? eventId = null)
    {
        return _data.Registrations
            .Where(item => eventId is null || item.EventId == eventId)
            .Select(item => new RegistrationView(
                item.Id,
                FindEvent(item.EventId).Name,
                GetCompetitorName(item),
                item.Rank,
                item.Points,
                item.Notes))
            .OrderBy(item => item.EventName)
            .ThenBy(item => item.Rank ?? int.MaxValue)
            .ThenBy(item => item.CompetitorName)
            .ToList();
    }

    public IReadOnlyList<LeaderboardRow> GetLeaderboard(EventType competitorType)
    {
        IEnumerable<(Guid Id, string Name)> competitors =
            competitorType == EventType.Individual
                ? _data.Participants
                    .Where(item => item.Type == ParticipantType.Individual)
                    .Select(item => (item.Id, item.Name))
                : _data.Teams.Select(item => (item.Id, item.Name));

        var ordered = competitors
            .Select(competitor =>
            {
                var results = _data.Registrations
                    .Where(item => item.CompetitorType == competitorType &&
                                   item.CompetitorId == competitor.Id &&
                                   item.Rank is not null)
                    .ToList();
                return new
                {
                    competitor.Id,
                    competitor.Name,
                    CompletedEvents = results.Count,
                    Wins = results.Count(item => item.Rank == 1),
                    TotalPoints = results.Sum(item => item.Points)
                };
            })
            .OrderByDescending(item => item.TotalPoints)
            .ThenByDescending(item => item.Wins)
            .ThenBy(item => item.Name)
            .ToList();

        return ordered.Select((item, index) => new LeaderboardRow(
            index + 1,
            item.Id,
            item.Name,
            item.CompletedEvents,
            item.Wins,
            item.TotalPoints)).ToList();
    }

    public Dictionary<string, int> GetStatistics() => new()
    {
        ["Individuals"] =
            _data.Participants.Count(item => item.Type == ParticipantType.Individual),
        ["TeamMembers"] =
            _data.Participants.Count(item => item.Type == ParticipantType.TeamMember),
        ["Teams"] = _data.Teams.Count,
        ["Events"] = _data.Events.Count,
        ["Results"] = _data.Registrations.Count(item => item.Rank is not null)
    };

    public void ExportLeaderboards(string path)
    {
        var builder = new StringBuilder();
        builder.AppendLine("RENDITJA INDIVIDUALE");
        builder.AppendLine("Pozita,Emri,Aktivitete,Fitore,Pike");
        foreach (var row in GetLeaderboard(EventType.Individual))
        {
            builder.AppendLine(
                $"{row.Position},{Csv(row.Name)},{row.CompletedEvents},{row.Wins},{row.TotalPoints}");
        }

        builder.AppendLine();
        builder.AppendLine("RENDITJA E EKIPEVE");
        builder.AppendLine("Pozita,Ekipi,Aktivitete,Fitore,Pike");
        foreach (var row in GetLeaderboard(EventType.Team))
        {
            builder.AppendLine(
                $"{row.Position},{Csv(row.Name)},{row.CompletedEvents},{row.Wins},{row.TotalPoints}");
        }

        File.WriteAllText(path, builder.ToString(), new UTF8Encoding(true));
    }

    public void AddDemoData()
    {
        if (_data.Participants.Count > 0 || _data.Teams.Count > 0 || _data.Events.Count > 0)
        {
            throw new ChallengeException(
                "Të dhënat demo mund të shtohen vetëm kur sistemi është bosh.");
        }

        var teamIds = new[]
        {
            AddTeam("Alpha"),
            AddTeam("Beta"),
            AddTeam("Gamma"),
            AddTeam("Delta")
        };

        for (var teamIndex = 0; teamIndex < teamIds.Length; teamIndex++)
        {
            for (var memberIndex = 1; memberIndex <= MaximumTeamMembers; memberIndex++)
            {
                var participantId = AddParticipant(
                    $"Anëtar {teamIndex + 1}-{memberIndex}",
                    ParticipantType.TeamMember);
                AssignMember(participantId, teamIds[teamIndex]);
            }
        }

        var individualIds = Enumerable.Range(1, MaximumIndividuals)
            .Select(index => AddParticipant(
                $"Individi {index}",
                ParticipantType.Individual,
                index > 15))
            .ToList();

        var individualEvents = new[]
        {
            AddEvent("Vrapim 100m", EventCategory.Sportiv, EventType.Individual),
            AddEvent("Kuiz Shkencor", EventCategory.Akademik, EventType.Individual),
            AddEvent("Sfidë Logjike", EventCategory.ProblemSolving, EventType.Individual)
        };

        var teamEvents = new[]
        {
            AddEvent("Stafetë Ekipore", EventCategory.Sportiv, EventType.Team),
            AddEvent("Projekt në Grup", EventCategory.ProblemSolving, EventType.Team)
        };

        foreach (var eventId in individualEvents)
        {
            foreach (var competitorId in individualIds.Take(15))
            {
                RegisterCompetitor(eventId, competitorId);
            }
        }

        foreach (var competitorId in individualIds.Skip(15))
        {
            RegisterCompetitor(individualEvents[0], competitorId);
        }

        foreach (var eventId in teamEvents)
        {
            foreach (var teamId in teamIds)
            {
                RegisterCompetitor(eventId, teamId);
            }
        }
    }

    private Participant FindParticipant(Guid id) =>
        _data.Participants.SingleOrDefault(item => item.Id == id)
        ?? throw new ChallengeException("Pjesëmarrësi nuk u gjet.");

    private Team FindTeam(Guid id) =>
        _data.Teams.SingleOrDefault(item => item.Id == id)
        ?? throw new ChallengeException("Ekipi nuk u gjet.");

    private ChallengeEvent FindEvent(Guid id) =>
        _data.Events.SingleOrDefault(item => item.Id == id)
        ?? throw new ChallengeException("Aktiviteti nuk u gjet.");

    private string GetCompetitorName(Registration registration) =>
        registration.CompetitorType == EventType.Individual
            ? FindParticipant(registration.CompetitorId).Name
            : FindTeam(registration.CompetitorId).Name;

    private static string ValidateName(string value, string fieldName)
    {
        var cleaned = string.Join(
            " ",
            value.Split(' ', StringSplitOptions.RemoveEmptyEntries));
        if (cleaned.Length < 2)
        {
            throw new ChallengeException(
                $"Emri i {fieldName} duhet të ketë të paktën 2 karaktere.");
        }

        return cleaned;
    }

    private static void EnsureUniqueName(
        IEnumerable<string> names,
        string candidate,
        string entityName)
    {
        if (names.Any(name => string.Equals(
                name,
                candidate,
                StringComparison.CurrentCultureIgnoreCase)))
        {
            throw new ChallengeException($"Ekziston një {entityName} me këtë emër.");
        }
    }

    private static string Csv(string value) =>
        $"\"{value.Replace("\"", "\"\"", StringComparison.Ordinal)}\"";

    private void Save() => _store.Save(_data);
}
