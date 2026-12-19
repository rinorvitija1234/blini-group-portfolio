using System.ComponentModel.DataAnnotations;
using BliniGroup.Api.Data;
using BliniGroup.Api.Domain;
using BliniGroup.Api.Security;
using BliniGroup.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace BliniGroup.Api.Controllers;

[ApiController, Route("api/auth")]
public sealed class AuthController(AppDbContext db, JwtService jwt, IConfiguration config, AuditService audit) : ControllerBase
{
    public sealed record LoginRequest([Required, EmailAddress] string Email, [Required, MinLength(8)] string Password);
    public sealed record ChangePasswordRequest([Required] string CurrentPassword, [Required, MinLength(10)] string NewPassword);

    [HttpPost("login"), EnableRateLimiting("login")]
    public async Task<IActionResult> Login(LoginRequest request)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await db.Users.Include(x => x.Role).SingleOrDefaultAsync(x => x.Email == email);
        if (user is null || user.Status != UserStatus.Active || user.LockedUntil > DateTime.UtcNow || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
        {
            if (user is not null)
            {
                user.FailedLoginCount++;
                if (user.FailedLoginCount >= 5) user.LockedUntil = DateTime.UtcNow.AddMinutes(15);
                await db.SaveChangesAsync();
            }
            return Unauthorized(new { error = "Email ose fjalëkalim i pasaktë." });
        }

        var refresh = jwt.CreateRefreshToken();
        user.RefreshTokenHash = JwtService.HashToken(refresh);
        user.RefreshTokenExpiry = DateTime.UtcNow.AddDays(config.GetValue<int>("Jwt:RefreshDays", 7));
        user.LastLoginAt = DateTime.UtcNow;
        user.FailedLoginCount = 0;
        user.LockedUntil = null;
        await db.SaveChangesAsync();
        SetRefreshCookie(refresh, user.RefreshTokenExpiry.Value);
        await audit.WriteAsync(user.Id, "LOGIN", "User", user.Id);
        return Ok(AuthResponse(user, jwt.CreateAccessToken(user)));
    }

    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh()
    {
        if (!Request.Cookies.TryGetValue("blini_refresh", out var refresh)) return Unauthorized();
        var hash = JwtService.HashToken(refresh);
        var user = await db.Users.Include(x => x.Role).SingleOrDefaultAsync(x => x.RefreshTokenHash == hash && x.RefreshTokenExpiry > DateTime.UtcNow && x.Status == UserStatus.Active);
        if (user is null) return Unauthorized();
        var next = jwt.CreateRefreshToken();
        user.RefreshTokenHash = JwtService.HashToken(next);
        user.RefreshTokenExpiry = DateTime.UtcNow.AddDays(config.GetValue<int>("Jwt:RefreshDays", 7));
        await db.SaveChangesAsync();
        SetRefreshCookie(next, user.RefreshTokenExpiry.Value);
        return Ok(AuthResponse(user, jwt.CreateAccessToken(user)));
    }

    [Authorize, HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        var user = await db.Users.FindAsync(CurrentUser.Id(User));
        if (user is not null) { user.RefreshTokenHash = null; user.RefreshTokenExpiry = null; await db.SaveChangesAsync(); }
        Response.Cookies.Delete("blini_refresh");
        return NoContent();
    }

    [Authorize, HttpGet("me")]
    public async Task<IActionResult> Me()
    {
        var user = await db.Users.Include(x => x.Role).SingleAsync(x => x.Id == CurrentUser.Id(User));
        return Ok(AuthResponse(user, null));
    }

    [Authorize, HttpPost("change-password")]
    public async Task<IActionResult> ChangePassword(ChangePasswordRequest request)
    {
        var user = await db.Users.FindAsync(CurrentUser.Id(User)) ?? throw new KeyNotFoundException();
        if (!BCrypt.Net.BCrypt.Verify(request.CurrentPassword, user.PasswordHash)) return BadRequest(new { error = "Fjalëkalimi aktual nuk është i saktë." });
        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.NewPassword);
        user.RefreshTokenHash = null;
        await db.SaveChangesAsync();
        await audit.WriteAsync(user.Id, "PASSWORD_CHANGED", "User", user.Id);
        return NoContent();
    }

    [HttpPost("forgot-password")]
    public IActionResult ForgotPassword() => Ok(new { message = "Nëse llogaria ekziston, udhëzimet do të dërgohen me email." });

    private void SetRefreshCookie(string value, DateTime expires) => Response.Cookies.Append("blini_refresh", value,
        new CookieOptions { HttpOnly = true, Secure = !HttpContext.RequestServices.GetRequiredService<IHostEnvironment>().IsDevelopment(), SameSite = SameSiteMode.Strict, Expires = expires, Path = "/api/auth" });

    private static object AuthResponse(User u, string? accessToken) => new
    {
        accessToken,
        user = new { u.Id, u.Email, u.FirstName, u.LastName, role = u.Role.Name, u.AvatarUrl }
    };
}
