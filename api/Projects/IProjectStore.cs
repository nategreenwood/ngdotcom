namespace api.Projects;

/// <summary>
/// Where project content comes from. The function depends on this interface,
/// not on a file, so the source can change (JSON today, a table later)
/// and tests can hand in a fake.
/// </summary>
public interface IProjectStore
{
    IReadOnlyList<Project> GetAll();
}
