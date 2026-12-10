using System.Security.Claims;
using VeterinerKlinikSistemi.Models;

namespace VeterinerKlinikSistemi.Services;

public class CurrentUserService : ICurrentUserService
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentUserService(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    private ClaimsPrincipal? Principal => _httpContextAccessor.HttpContext?.User;

    public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated == true;

    public string? UserId => IsAuthenticated ? Principal!.FindFirstValue(ClaimTypes.NameIdentifier) : null;

    public bool IsAdmin => IsAuthenticated && Principal!.IsInRole(AppRoles.Admin);

    public bool IsVeterinarian => IsAuthenticated && Principal!.IsInRole(AppRoles.Veteriner);

    public bool IsMember => IsAuthenticated && Principal!.IsInRole(AppRoles.Uye);
}
