using Microsoft.AspNetCore.Mvc;
using VeterinerKlinikSistemi.Services;

namespace VeterinerKlinikSistemi.Controllers.Api;

/// <summary>
/// Tüm REST API controller'larının ortak tabanı. [ApiController] sayesinde geçersiz istekler
/// (eksik/yanlış parametre) otomatik olarak 400 ValidationProblem döner. Hatalar RFC 7807
/// "problem details" biçiminde JSON olarak verilir.
/// </summary>
[ApiController]
[Produces("application/json")]
public abstract class ApiControllerBase : ControllerBase
{
    /// <summary>
    /// Yetki gerektiren uç noktalar hem tarayıcı oturumunu (Identity çerezi; Swagger arayüzü) hem de
    /// /api/auth/token ile alınan Bearer token'ı (Postman, curl, MCP istemcileri) kabul eder.
    /// Değerler IdentityConstants.ApplicationScheme ve IdentityConstants.BearerScheme ile aynıdır.
    /// </summary>
    public const string CookieOrBearer = "Identity.Application,Identity.Bearer";

    /// <summary>
    /// Service katmanının başarısız sonucunu HTTP durum koduna çevirir:
    /// Validation → 400, NotFound → 404, Forbidden → 403, Conflict → 409.
    /// </summary>
    protected ObjectResult Failure(ServiceResult result)
    {
        var (status, title) = result.ErrorType switch
        {
            ServiceErrorType.NotFound => (StatusCodes.Status404NotFound, "Kayıt bulunamadı"),
            ServiceErrorType.Forbidden => (StatusCodes.Status403Forbidden, "Yetkisiz işlem"),
            ServiceErrorType.Conflict => (StatusCodes.Status409Conflict, "Çakışma"),
            _ => (StatusCodes.Status400BadRequest, "Geçersiz istek")
        };

        var problem = ProblemDetailsFactory.CreateProblemDetails(
            HttpContext, statusCode: status, title: title, detail: result.ErrorMessage);
        problem.Extensions["errors"] = result.Errors;

        return new ObjectResult(problem) { StatusCode = status };
    }

    /// <summary>404 + problem details (kayıt yok veya kullanıcının erişimine kapalı).</summary>
    protected ObjectResult NotFoundProblem(string detail) =>
        Failure(ServiceResult.NotFound(detail));
}
