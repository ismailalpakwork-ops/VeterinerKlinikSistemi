using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinikSistemi.Services;

namespace VeterinerKlinikSistemi.Areas.Uye.Controllers;

/// <summary>
/// Üye paneli ("Hesabım") controller'larının ortak tabanı. Giriş yapmış her kullanıcı kendi
/// hesabıyla işlem yapabilir; rol fark etmeksizin yalnızca KENDİ hayvanları ve randevuları görünür.
/// Controller'lar DbContext kullanmaz. Sahiplik (IDOR) kontrolü Service katmanında yapılır:
/// başka bir kullanıcıya ait Id istendiğinde servis NotFound döner, burada 404'e çevrilir.
/// </summary>
[Area("Uye")]
[Authorize]
[AutoValidateAntiforgeryToken]
public abstract class MemberPanelControllerBase : Controller
{
    /// <summary>NotFound → 404, Forbidden → erişim engellendi. Doğrulama/çakışma hatalarında null döner.</summary>
    protected IActionResult? ToHttpFailure(ServiceResult result) => result.ErrorType switch
    {
        ServiceErrorType.NotFound => NotFound(),
        ServiceErrorType.Forbidden => Forbid(),
        _ => null
    };

    protected void Success(string message) => TempData["Success"] = message;
    protected void Error(string message) => TempData["Error"] = message;

    /// <summary>Servis hatalarını formun üstündeki özet alanında göstermek için ModelState'e ekler.</summary>
    protected void AddErrors(ServiceResult result)
    {
        foreach (var error in result.Errors)
            ModelState.AddModelError(string.Empty, error);
    }
}
