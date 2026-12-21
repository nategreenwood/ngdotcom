using api.Projects;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;

namespace api.Tests;

public sealed class GetProjectsTests
{
    // A hand-written fake: the function only needs "something that returns projects".
    private sealed class FakeStore(params Project[] projects) : IProjectStore
    {
        public IReadOnlyList<Project> GetAll() => projects;
    }

    [Fact]
    public void Returns_200_with_the_store_contents()
    {
        var project = new Project("a", "A", "Summary", ["C#"]);
        var function = new GetProjects(new FakeStore(project), NullLogger<GetProjects>.Instance);

        var result = function.Run(new DefaultHttpContext().Request);

        var ok = Assert.IsType<OkObjectResult>(result);
        var body = Assert.IsAssignableFrom<IReadOnlyList<Project>>(ok.Value);
        Assert.Equal([project], body);
    }
}
