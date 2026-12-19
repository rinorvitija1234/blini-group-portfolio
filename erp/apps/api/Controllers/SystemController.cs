using BliniGroup.Api.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BliniGroup.Api.Controllers;

[ApiController, Route("api/system")]
public sealed class SystemController(AppDbContext db, IHostEnvironment environment, IConfiguration configuration) : ControllerBase
{
    [AllowAnonymous, HttpGet("company")]
    [ResponseCache(Duration = 300, Location = ResponseCacheLocation.Any)]
    public IActionResult Company() => Ok(new
    {
        name = configuration["Company:Name"], businessNumber = configuration["Company:BusinessNumber"],
        fiscalNumber = configuration["Company:FiscalNumber"], vatNumber = configuration["Company:VatNumber"],
        address = configuration["Company:Address"], phone1 = configuration["Company:Phone1"], phone2 = configuration["Company:Phone2"]
    });

    [AllowAnonymous, HttpGet("health")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Health(CancellationToken ct)
    {
        var canConnect = false;
        try { canConnect = await db.Database.CanConnectAsync(ct); } catch { /* no connection details leaked */ }
        return canConnect
            ? Ok(new { status = "healthy", database = "connected", environment = environment.EnvironmentName, utc = DateTime.UtcNow })
            : StatusCode(StatusCodes.Status503ServiceUnavailable, new { status = "unhealthy", database = "unavailable", utc = DateTime.UtcNow });
    }

    [Authorize(Roles = "Super Admin,Admin"), HttpGet("readiness")]
    public async Task<IActionResult> Readiness(CancellationToken ct)
    {
        var migrations = await db.Database.GetPendingMigrationsAsync(ct);
        return Ok(new { database = "connected", pendingMigrations = migrations, ready = !migrations.Any() });
    }
}
