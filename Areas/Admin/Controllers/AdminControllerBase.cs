using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinikSistemi.Models;
using VeterinerKlinikSistemi.Services;

namespace VeterinerKlinikSistemi.Areas.Admin.Controllers;

/// <summary>
/// Admin paneli controller'larının ortak tabanı. Controller'lar DbContext kullanmaz;
/// yalnızca Service katmanını çağırır ve ServiceResult'ı MVC karşılığına çevirir.
/// Yetki: [Authorize(Roles = "Admin")] — ayrıca servisler de Admin kontrolünü kendi içinde tekrar yapar.
/// </summary>
[Area("Admin")]
[Authorize(Roles = AppRoles.Admin)]
[AutoValidateAntiforgeryToken]
public abstract class AdminControllerBase : Controller
{
    /// <summary>
    /// NotFound / Forbidden sonuçlarını HTTP karşılığına çevirir; doğrulama ve çakışma hatalarında
    /// null döner (çağıran taraf mesajları forma ekleyip formu yeniden gösterir).
    /// </summary>
    protected IActionResult? ToHttpFailure(ServiceResult result) => result.ErrorType switch
    {
        ServiceErrorType.NotFound => NotFound(),
        ServiceErrorType.Forbidden => Forbid(),
        _ => null
    };

    /// <summary>Servisten gelen iş kuralı hatalarını formun üstündeki özet alana ekler.</summary>
    protected void AddErrors(ServiceResult result)
    {
        foreach (var error in result.Errors)
            ModelState.AddModelError(string.Empty, error);
    }

    protected void Success(string message) => TempData["Success"] = message;
    protected void Error(string message) => TempData["Error"] = message;
}
