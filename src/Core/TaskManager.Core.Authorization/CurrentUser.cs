using System.Security.Claims;
using Microsoft.AspNetCore.Http;

namespace TaskManager.Core.Authorization;

public class CurrentUser : ICurrentUser
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentUser(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    private ClaimsPrincipal? Principal => _httpContextAccessor.HttpContext?.User;

    public Guid UserId
    {
        get
        {
            var value = Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
            return Guid.TryParse(value, out var id) ? id : Guid.Empty;
        }
    }

    public string Email
        => Principal?.FindFirstValue(ClaimTypes.Email) ?? string.Empty;

    public bool IsAuthenticated
        => Principal?.Identity?.IsAuthenticated ?? false;

    public IEnumerable<string> Roles
        => Principal?.FindAll(ClaimTypes.Role).Select(c => c.Value) ?? [];
}
