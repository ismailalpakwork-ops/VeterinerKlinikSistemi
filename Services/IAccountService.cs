using Microsoft.AspNetCore.Identity;
using VeterinerKlinikSistemi.Models.ViewModels;

namespace VeterinerKlinikSistemi.Services;

/// <summary>
/// Kimlik doğrulama iş mantığı. Controller'lar UserManager/SignInManager'a
/// doğrudan değil bu servis üzerinden erişir.
/// </summary>
public interface IAccountService
{
    Task<SignInResult> LoginAsync(LoginViewModel model);
    Task<IdentityResult> RegisterAsync(RegisterViewModel model);
    Task LogoutAsync();

    /// <summary>
    /// E-posta/şifre doğrulanırsa Identity'nin Bearer token şemasıyla erişim belirteci üretir.
    /// Başarılı olursa belirteç JSON'u (accessToken, expiresIn, refreshToken) yanıta doğrudan yazılır.
    /// MCP istemcileri (Claude Desktop vb.) çerez taşıyamadığı için /mcp'ye bu belirteçle bağlanır.
    /// </summary>
    Task<SignInResult> IssueAccessTokenAsync(string email, string password);
}
