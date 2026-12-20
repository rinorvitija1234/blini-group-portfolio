using System.Text.Json;

namespace StudentSkillsChallenge.Core;

public interface IDataStore
{
    ChallengeData Load();
    void Save(ChallengeData data);
}

public sealed class JsonDataStore : IDataStore
{
    private readonly string _path;
    private readonly JsonSerializerOptions _options = new()
    {
        WriteIndented = true
    };

    public JsonDataStore(string path)
    {
        _path = path;
    }

    public ChallengeData Load()
    {
        if (!File.Exists(_path))
        {
            return new ChallengeData();
        }

        var json = File.ReadAllText(_path);
        return JsonSerializer.Deserialize<ChallengeData>(json, _options)
               ?? new ChallengeData();
    }

    public void Save(ChallengeData data)
    {
        var directory = Path.GetDirectoryName(_path);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var temporaryPath = _path + ".tmp";
        File.WriteAllText(temporaryPath, JsonSerializer.Serialize(data, _options));
        File.Move(temporaryPath, _path, true);
    }
}

public sealed class MemoryDataStore : IDataStore
{
    private ChallengeData _data = new();

    public ChallengeData Load() => _data;

    public void Save(ChallengeData data) => _data = data;
}
