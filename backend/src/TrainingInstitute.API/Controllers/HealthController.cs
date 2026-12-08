using Microsoft.AspNetCore.Mvc;
using TrainingInstitute.Infrastructure.Persistence;

namespace TrainingInstitute.API.Controllers;

[ApiController]
[Route("health")]
public sealed class HealthController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken ct)
    {
        bool dbReady = await db.Database.CanConnectAsync(ct);
        if (!dbReady)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new { status = "unhealthy", database = "unreachable" });
        }

        return Ok(new { status = "healthy", database = "connected" });
    }
}
