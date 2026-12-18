using Microsoft.AspNetCore.Authentication.BearerToken;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinikSistemi.DTOs.Api;
using VeterinerKlinikSistemi.Services;

namespace VeterinerKlinikSistemi.Controllers.Api;

/// <summary>
/// Erişim belirteci (Bearer token) üretimi. MCP sunucusu (/mcp) çerez yerine bu belirteçle korunur;
/// belirteç kullanıcının kimliğini ve rollerini taşır, araçlar yalnızca o kullanıcının verisini döner.
/// </summary>
[Route("api/auth")]
[Tags("Kimlik Doğrulama")]
[AllowAnonymous]
public class AuthApiController : ApiControllerBase
{
    private readonly IAccountService _accountService;

    public AuthApiController(IAccountService accountService) => _accountService = accountService;

    /// <summary>
    /// E-posta ve şifre ile erişim belirteci alır. Dönen accessToken, MCP istemcisinde ve yetki gerektiren
    /// REST uç noktalarında "Authorization: Bearer {accessToken}" başlığı olarak kullanılır (varsayılan süre 8 saat).
    /// </summary>
    [HttpPost("token")]
    [Consumes("application/json")]
    [ProducesResponseType<AccessTokenResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Token([FromBody] TokenRequestDto dto)
    {
        var result = await _accountService.IssueAccessTokenAsync(dto.Email, dto.Password);

        // Başarılı girişte belirteç JSON'u Bearer token handler tarafından yanıta zaten yazıldı.
        if (result.Succeeded)
            return new EmptyResult();

        var detail = result.IsLockedOut
            ? "Çok fazla hatalı deneme nedeniyle hesap geçici olarak kilitlendi. Birkaç dakika sonra tekrar deneyin."
            : "E-posta veya şifre hatalı.";

        return Problem(statusCode: StatusCodes.Status401Unauthorized, title: "Giriş başarısız", detail: detail);
    }
}
