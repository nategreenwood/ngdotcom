namespace api.Projects;

/// <summary>
/// One portfolio entry, as served by <c>GET /api/projects</c>.
/// A positional record: the compiler generates the constructor, init-only
/// properties, value equality and a readable ToString().
/// </summary>
public sealed record Project(
    string Slug,
    string Name,
    string Summary,
    IReadOnlyList<string> Tags,
    string? RepoUrl = null,
    string? SiteUrl = null);
