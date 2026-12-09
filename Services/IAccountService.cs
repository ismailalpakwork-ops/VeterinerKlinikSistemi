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
}
