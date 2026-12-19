using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using BliniGroup.Api.Data;
using BliniGroup.Api.Domain;
using BliniGroup.Api.Security;
using BliniGroup.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BliniGroup.Api.Controllers;

[ApiController, Authorize, Route("api")]
public sealed class AdminController(AppDbContext db, AuditService audit) : ControllerBase
{
    public sealed record UserRequest([Required, EmailAddress] string Email, [Required] string FirstName, [Required] string LastName, string? Phone, Guid RoleId, string? Password);
    public sealed record ExpenseRequest(Guid CategoryId, [Range(0.01, double.MaxValue)] decimal Amount, DateTime Date, [Required] string PaymentMethod, [Required] string Description, string? AttachmentUrl);

    [HttpGet("users"), Authorize(Roles = "Super Admin,Admin")]
    public async Task<IActionResult> Users(CancellationToken ct) => Ok(await db.Users.AsNoTracking().Include(x => x.Role).OrderBy(x => x.FirstName).Select(x => new { x.Id, x.Email, x.FirstName, x.LastName, x.Phone, role = x.Role.Name, x.RoleId, x.Status, x.LastLoginAt, x.CreatedAt }).ToListAsync(ct));

    [HttpPost("users"), Authorize(Roles = "Super Admin,Admin")]
    public async Task<IActionResult> AddUser(UserRequest request, CancellationToken ct)
    {
        var user = new User { Email = request.Email.Trim().ToLowerInvariant(), FirstName = request.FirstName.Trim(), LastName = request.LastName.Trim(), Phone = request.Phone, RoleId = request.RoleId, PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password ?? "Blini2026!") };
        db.Users.Add(user); await db.SaveChangesAsync(ct); await audit.WriteAsync(CurrentUser.Id(User), "CREATE", "User", user.Id, newValue: new { user.Email, user.RoleId }); return Ok(new { user.Id, user.Email });
    }

    [HttpPatch("users/{id:guid}/status"), Authorize(Roles = "Super Admin,Admin")]
    public async Task<IActionResult> UserStatus(Guid id, [FromBody] UserStatus status, CancellationToken ct)
    {
        if (id == CurrentUser.Id(User)) throw new InvalidOperationException("Nuk mund të bllokoni llogarinë tuaj.");
        var user = await db.Users.FindAsync([id], ct) ?? throw new KeyNotFoundException(); var old = user.Status; user.Status = status; user.RefreshTokenHash = null; await db.SaveChangesAsync(ct); await audit.WriteAsync(CurrentUser.Id(User), "STATUS_CHANGED", "User", id, old, status); return NoContent();
    }

    [HttpGet("roles")]
    public async Task<IActionResult> Roles(CancellationToken ct) => Ok(await db.Roles.AsNoTracking().Include(x => x.RolePermissions).ThenInclude(x => x.Permission).Select(x => new { x.Id, x.Name, x.Description, permissions = x.RolePermissions.Select(r => r.Permission.Code), userCount = x.Users.Count }).ToListAsync(ct));

    [HttpGet("payments")]
    public async Task<IActionResult> Payments(CancellationToken ct) => Ok(await db.Payments.AsNoTracking().Include(x => x.Invoice).Include(x => x.Customer).OrderByDescending(x => x.PaidAt).Select(x => new { x.Id, invoice = x.Invoice == null ? null : x.Invoice.Number, customer = x.Customer == null ? null : x.Customer.Name, x.Direction, x.Amount, x.PaymentMethod, x.Reference, x.PaidAt, x.Notes }).ToListAsync(ct));

    [HttpGet("expenses")]
    public async Task<IActionResult> Expenses(CancellationToken ct) => Ok(await db.Expenses.AsNoTracking().Include(x => x.Category).Include(x => x.CreatedBy).OrderByDescending(x => x.Date).Select(x => new { x.Id, category = x.Category.Name, x.CategoryId, x.Amount, x.Date, x.PaymentMethod, x.Description, createdBy = x.CreatedBy.FirstName + " " + x.CreatedBy.LastName, x.AttachmentUrl }).ToListAsync(ct));

    [HttpGet("expense-categories")]
    public async Task<IActionResult> ExpenseCategories(CancellationToken ct) => Ok(await db.ExpenseCategories.AsNoTracking().OrderBy(x => x.Name).ToListAsync(ct));

    [HttpPost("expenses"), Authorize(Roles = "Super Admin,Admin,Finance User")]
    public async Task<IActionResult> AddExpense(ExpenseRequest request, CancellationToken ct) { var x = new Expense { CategoryId = request.CategoryId, Amount = request.Amount, Date = request.Date, PaymentMethod = request.PaymentMethod, Description = request.Description, AttachmentUrl = request.AttachmentUrl, CreatedById = CurrentUser.Id(User) }; db.Add(x); await db.SaveChangesAsync(ct); await audit.WriteAsync(CurrentUser.Id(User), "CREATE", "Expense", x.Id, newValue: request); return Ok(x); }

    [HttpGet("notifications")]
    public async Task<IActionResult> Notifications(CancellationToken ct) { var userId = CurrentUser.Id(User); return Ok(await db.Notifications.Where(x => x.UserId == null || x.UserId == userId).OrderByDescending(x => x.CreatedAt).Take(100).ToListAsync(ct)); }

    [HttpPost("notifications/{id:guid}/read")]
    public async Task<IActionResult> ReadNotification(Guid id, CancellationToken ct) { var x = await db.Notifications.FindAsync([id], ct) ?? throw new KeyNotFoundException(); x.ReadAt = DateTime.UtcNow; await db.SaveChangesAsync(ct); return NoContent(); }

    [HttpGet("audit-logs"), Authorize(Roles = "Super Admin,Admin")]
    public async Task<IActionResult> AuditLogs([FromQuery] string? entityType, [FromQuery] int page = 1, CancellationToken ct = default)
    {
        var q = db.AuditLogs.AsNoTracking().Include(x => x.User).AsQueryable(); if (!string.IsNullOrWhiteSpace(entityType)) q = q.Where(x => x.EntityType == entityType); var total = await q.CountAsync(ct);
        var items = await q.OrderByDescending(x => x.CreatedAt).Skip((Math.Max(page, 1) - 1) * 50).Take(50).Select(x => new { x.Id, user = x.User == null ? "System" : x.User.FirstName + " " + x.User.LastName, x.Action, x.EntityType, x.EntityId, x.IpAddress, x.CreatedAt }).ToListAsync(ct); return Ok(new { items, total });
    }

    [HttpGet("settings"), Authorize(Roles = "Super Admin,Admin")]
    public async Task<IActionResult> Settings(CancellationToken ct) => Ok(await db.Settings.AsNoTracking().ToDictionaryAsync(x => x.Key, x => JsonSerializer.Deserialize<object>(x.Value), ct));

    [HttpPut("settings/{key}"), Authorize(Roles = "Super Admin")]
    public async Task<IActionResult> Setting(string key, [FromBody] JsonElement value, CancellationToken ct) { var x = await db.Settings.SingleOrDefaultAsync(x => x.Key == key, ct); if (x is null) { x = new Setting { Key = key, Value = value.GetRawText(), Group = key.Split('.')[0] }; db.Add(x); } else x.Value = value.GetRawText(); await db.SaveChangesAsync(ct); await audit.WriteAsync(CurrentUser.Id(User), "UPDATE", "Setting", x.Id, newValue: value); return NoContent(); }
}
