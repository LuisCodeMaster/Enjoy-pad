using System.Text.Json;
using System.Text.Json.Serialization;
using InputSoftware.Core.Models;

namespace InputSoftware.Core;

public sealed class ProfileStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
    };

    public string ProfilesDirectory { get; }

    public ProfileStore()
    {
        ProfilesDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "InputSoftware", "profiles");
        Directory.CreateDirectory(ProfilesDirectory);
    }

    public IReadOnlyList<string> ListProfileNames()
        => Directory.EnumerateFiles(ProfilesDirectory, "*.json")
            .Select(Path.GetFileNameWithoutExtension)
            .Where(n => n is not null)
            .Select(n => n!)
            .OrderBy(n => n)
            .ToList();

    public Profile Load(string name)
    {
        var path = GetPath(name);
        var json = File.ReadAllText(path);
        return JsonSerializer.Deserialize<Profile>(json, JsonOptions)
            ?? throw new InvalidDataException($"Profile '{name}' could not be read.");
    }

    public void Save(Profile profile)
    {
        var json = JsonSerializer.Serialize(profile, JsonOptions);
        File.WriteAllText(GetPath(profile.Name), json);
    }

    public void Delete(string name)
    {
        var path = GetPath(name);
        if (File.Exists(path)) File.Delete(path);
    }

    private string GetPath(string name) => Path.Combine(ProfilesDirectory, $"{SanitizeFileName(name)}.json");

    private static string SanitizeFileName(string name)
    {
        foreach (var c in Path.GetInvalidFileNameChars())
            name = name.Replace(c, '_');
        return name;
    }
}
