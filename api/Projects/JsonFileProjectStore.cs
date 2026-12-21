using System.Text.Json;
using System.Text.Json.Serialization;

namespace api.Projects;

/// <summary>
/// Reads projects from a JSON file once, validates them, and caches the result.
/// Registered as a singleton, so the file is parsed at most once per worker process.
/// </summary>
public sealed class JsonFileProjectStore : IProjectStore
{
    /// <summary>Default location: content/projects.json next to the built api.dll.</summary>
    public static string DefaultPath => Path.Combine(AppContext.BaseDirectory, "content", "projects.json");

    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        // Web defaults: camelCase names, case-insensitive matching.
        // The next two are off by default for historical reasons; Microsoft recommends
        // turning both on in new code (.NET 9+):
        RespectRequiredConstructorParameters = true, // a missing "name" throws instead of becoming null
        RespectNullableAnnotations = true,           // "name": null throws, because Name is string, not string?
        // A key the record doesn't know (a typo like "summery") throws instead of being ignored.
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    private readonly Lazy<IReadOnlyList<Project>> _projects;

    public JsonFileProjectStore(string path)
    {
        // Lazy<T> defers the read to the first request and is thread-safe by default,
        // so two concurrent first requests still parse the file only once.
        // It also caches a failure: a bad file keeps returning errors until the next deploy, which is intended.
        _projects = new Lazy<IReadOnlyList<Project>>(() => Load(path));
    }

    public IReadOnlyList<Project> GetAll() => _projects.Value;

    private static IReadOnlyList<Project> Load(string path)
    {
        using var stream = File.OpenRead(path);
        var projects = JsonSerializer.Deserialize<List<Project>>(stream, Options)
            ?? throw new InvalidDataException($"{path} contains null instead of a JSON array.");

        // The serializer checks shape and nulls; these are content rules it can't know about.
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var p in projects)
        {
            if (string.IsNullOrWhiteSpace(p.Slug) || string.IsNullOrWhiteSpace(p.Name) || string.IsNullOrWhiteSpace(p.Summary))
            {
                throw new InvalidDataException($"{path}: every project needs a non-blank slug, name and summary.");
            }
            // RespectNullableAnnotations can't see inside generics, so ["C#", null] would slip through.
            if (p.Tags.Any(string.IsNullOrWhiteSpace))
            {
                throw new InvalidDataException($"{path}: project '{p.Slug}' has a null or blank tag.");
            }
            if (!seen.Add(p.Slug))
            {
                throw new InvalidDataException($"{path}: slug '{p.Slug}' appears more than once.");
            }
        }

        return projects.AsReadOnly();
    }
}
