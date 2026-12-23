using api.Projects;

namespace api.Tests;

public sealed class JsonFileProjectStoreTests : IDisposable
{
    private readonly string _dir = Directory.CreateTempSubdirectory("ngdotcom-tests-").FullName;

    public void Dispose() => Directory.Delete(_dir, recursive: true);

    private string WriteJson(string json)
    {
        var path = Path.Combine(_dir, "projects.json");
        File.WriteAllText(path, json);
        return path;
    }

    [Fact]
    public void Reads_projects_with_optional_urls_left_out()
    {
        var path = WriteJson("""
            [
              { "slug": "a", "name": "A", "summary": "First", "tags": ["C#"], "repoUrl": "https://example.com/a" },
              { "slug": "b", "name": "B", "summary": "Second", "tags": [] }
            ]
            """);

        var projects = new JsonFileProjectStore(path).GetAll();

        Assert.Equal(2, projects.Count);
        Assert.Equal(new Project("a", "A", "First", projects[0].Tags, "https://example.com/a"), projects[0]);
        Assert.Equal(["C#"], projects[0].Tags);
        Assert.Null(projects[1].RepoUrl);
        Assert.Null(projects[1].SiteUrl);
    }

    [Fact]
    public void Parses_the_file_only_once()
    {
        var path = WriteJson("""[{ "slug": "a", "name": "A", "summary": "S", "tags": [] }]""");
        var store = new JsonFileProjectStore(path);

        var first = store.GetAll();
        File.Delete(path); // a second read would now throw
        var second = store.GetAll();

        Assert.Same(first, second);
    }

    [Theory]
    [InlineData("""[{ "name": "A", "summary": "S", "tags": [] }]""")]                         // missing slug
    [InlineData("""[{ "slug": "a", "name": null, "summary": "S", "tags": [] }]""")]          // null for a non-nullable string
    [InlineData("""[{ "slug": "a", "name": "A", "summery": "typo", "tags": [] }]""")]        // unknown key
    public void Rejects_json_that_does_not_match_the_record(string json)
    {
        var store = new JsonFileProjectStore(WriteJson(json));

        Assert.Throws<System.Text.Json.JsonException>(() => store.GetAll());
    }

    [Theory]
    [InlineData("""[{ "slug": " ", "name": "A", "summary": "S", "tags": [] }]""", "non-blank")]
    [InlineData("""[{ "slug": "a", "name": "A", "summary": "S", "tags": ["C#", null] }]""", "null or blank tag")]
    [InlineData("""[{ "slug": "a", "name": "A", "summary": "S", "tags": [] }, { "slug": "A", "name": "B", "summary": "S", "tags": [] }]""", "more than once")]
    public void Rejects_content_rule_violations(string json, string expectedMessagePart)
    {
        var store = new JsonFileProjectStore(WriteJson(json));

        var ex = Assert.Throws<InvalidDataException>(() => store.GetAll());
        Assert.Contains(expectedMessagePart, ex.Message);
    }

    [Fact]
    public void The_shipped_content_file_is_valid()
    {
        // content/projects.json is copied next to api.dll, which the test run also uses.
        var projects = new JsonFileProjectStore(JsonFileProjectStore.DefaultPath).GetAll();

        Assert.NotEmpty(projects);
    }
}
