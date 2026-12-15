using Microsoft.AspNetCore.Identity;
using VeterinerKlinikSistemi.Models;
using VeterinerKlinikSistemi.Models.Entities;
using VeterinerKlinikSistemi.Models.ViewModels;

namespace VeterinerKlinikSistemi.Services;

public class AccountService : IAccountService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly ILogger<AccountService> _logger;

    public AccountService(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        ILogger<AccountService> logger)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _logger = logger;
    }

    public async Task<SignInResult> LoginAsync(LoginViewModel model)
    {
        // Kullanıcı adı = e-posta. Hatalı denemelerde hesap geçici olarak kilitlenir.
        var result = await _signInManager.PasswordSignInAsync(
            model.Email.Trim(), model.Password, model.RememberMe, lockoutOnFailure: true);

        if (result.Succeeded)
            _logger.LogInformation("Kullanıcı giriş yaptı: {Email}", model.Email);
        else if (result.IsLockedOut)
            _logger.LogWarning("Hesap kilitlendi: {Email}", model.Email);

        return result;
    }

    public async Task<IdentityResult> RegisterAsync(RegisterViewModel model)
    {
        var email = model.Email.Trim();
        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FullName = model.FullName.Trim(),
            PhoneNumber = string.IsNullOrWhiteSpace(model.PhoneNumber) ? null : model.PhoneNumber.Trim(),
            EmailConfirmed = true
        };

        var result = await _userManager.CreateAsync(user, model.Password);
        if (!result.Succeeded)
            return result;

        // Kayıt olan herkes yalnızca "Uye" rolünü alır.
        var roleResult = await _userManager.AddToRoleAsync(user, AppRoles.Uye);
        if (!roleResult.Succeeded)
        {
            await _userManager.DeleteAsync(user);
            return roleResult;
        }

        await _signInManager.SignInAsync(user, isPersistent: false);
        _logger.LogInformation("Yeni üye kaydı: {Email}", email);
        return IdentityResult.Success;
    }

    public Task LogoutAsync() => _signInManager.SignOutAsync();

    public async Task<SignInResult> IssueAccessTokenAsync(string email, string password)
    {
        // Yalnızca bu istek için çerez yerine Bearer şeması kullanılır (SignInManager scoped).
        // Aynı lockout kuralı geçerlidir: art arda hatalı denemelerde hesap geçici olarak kilitlenir.
        _signInManager.AuthenticationScheme = IdentityConstants.BearerScheme;

        var result = await _signInManager.PasswordSignInAsync(
            email.Trim(), password, isPersistent: false, lockoutOnFailure: true);

        if (result.Succeeded)
            _logger.LogInformation("Erişim belirteci verildi: {Email}", email);
        else if (result.IsLockedOut)
            _logger.LogWarning("Hesap kilitlendi (token isteği): {Email}", email);

        return result;
    }
}
