namespace VeterinerKlinikSistemi.Models;

/// <summary>
/// Uygulamadaki rol adları. [Authorize(Roles = AppRoles.Admin)] gibi kullanımlarda
/// yazım hatasını önlemek için sabit olarak tutulur.
/// </summary>
public static class AppRoles
{
    public const string Admin = "Admin";
    public const string Veteriner = "Veteriner";
    public const string Uye = "Uye";

    public static readonly string[] All = { Admin, Veteriner, Uye };
}
