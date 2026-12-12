using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinikSistemi.Models;
using VeterinerKlinikSistemi.Services;

namespace VeterinerKlinikSistemi.Areas.Veteriner.Controllers;

/// <summary>
/// Veteriner paneli controller'larının ortak tabanı. Yalnızca "Veteriner" rolü erişebilir.
/// Controller'lar DbContext kullanmaz; hekimin yalnızca kendi kayıtlarını görmesi (IDOR)
/// Service katmanında, Appointment.VeterinarianId == hesaba bağlı veteriner kaydı şartıyla sağlanır.
/// </summary>
[Area("Veteriner")]
[Authorize(Roles = AppRoles.Veteriner)]
[AutoValidateAntiforgeryToken]
public abstract class VetPanelControllerBase : Controller
{
    /// <summary>
    /// NotFound → 404, Forbidden (hesap bir veteriner kaydına bağlı değil) → bilgilendirme sayfası.
    /// Doğrulama hatalarında null döner; çağıran taraf mesajı gösterir.
    /// </summary>
    protected IActionResult? ToHttpFailure(ServiceResult result) => result.ErrorType switch
    {
        ServiceErrorType.NotFound => NotFound(),
        ServiceErrorType.Forbidden => View("NotLinked", result.ErrorMessage),
        _ => null
    };

    protected void Success(string message) => TempData["Success"] = message;
    protected void Error(string message) => TempData["Error"] = message;
}
