using System.Net;
using Microsoft.EntityFrameworkCore;

namespace BliniGroup.Api.Infrastructure;

public sealed class ApiExceptionMiddleware(RequestDelegate next, ILogger<ApiExceptionMiddleware> logger)
{
    public async Task Invoke(HttpContext context)
    {
        try { await next(context); }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unhandled API error for {Method} {Path}", context.Request.Method, context.Request.Path);
            var (status, title) = ex switch
            {
                KeyNotFoundException => (HttpStatusCode.NotFound, "Nuk u gjet"),
                InvalidOperationException => (HttpStatusCode.Conflict, "Veprimi nuk lejohet"),
                UnauthorizedAccessException => (HttpStatusCode.Unauthorized, "Nuk jeni të autorizuar"),
                DbUpdateException => (HttpStatusCode.Conflict, "Të dhënat bien ndesh me një rregull të sistemit"),
                _ => (HttpStatusCode.InternalServerError, "Ndodhi një gabim i papritur")
            };
            context.Response.StatusCode = (int)status;
            await context.Response.WriteAsJsonAsync(new { error = title, detail = context.RequestServices.GetRequiredService<IHostEnvironment>().IsDevelopment() ? ex.Message : null, traceId = context.TraceIdentifier });
        }
    }
}
