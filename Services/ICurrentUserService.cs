namespace VeterinerKlinikSistemi.Services;

/// <summary>
/// İsteği yapan kullanıcının kimliği ve rolleri. MVC, REST API ve MCP isteklerinin hepsi
/// HTTP üzerinden geldiği için tek bir kaynaktan (HttpContext.User) okunur.
/// Servisler sahiplik (IDOR) kontrolünü bu bilgiyle kendi içinde yapar; controller'ın
/// kontrolü unutması veriyi açığa çıkarmaz.
/// </summary>
public interface ICurrentUserService
{
    string? UserId { get; }
    bool IsAuthenticated { get; }
    bool IsAdmin { get; }
    bool IsVeterinarian { get; }
    bool IsMember { get; }
}
