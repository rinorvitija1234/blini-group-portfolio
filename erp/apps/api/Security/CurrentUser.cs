using System.Security.Claims;

namespace BliniGroup.Api.Security;

public static class CurrentUser
{
    public static Guid Id(ClaimsPrincipal user) =>
        Guid.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier) ?? user.FindFirstValue("sub"), out var id)
            ? id : throw new UnauthorizedAccessException("Sesioni nuk është i vlefshëm.");
}
