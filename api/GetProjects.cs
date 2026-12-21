using api.Projects;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;

namespace api;

/// <summary>GET /api/projects: the portfolio list, as JSON.</summary>
public class GetProjects(IProjectStore store, ILogger<GetProjects> logger)
{
    [Function("projects")]
    public IActionResult Run([HttpTrigger(AuthorizationLevel.Anonymous, "get")] HttpRequest req)
    {
        var projects = store.GetAll();
        logger.LogInformation("Returning {Count} projects.", projects.Count);
        return new OkObjectResult(projects);
    }
}
