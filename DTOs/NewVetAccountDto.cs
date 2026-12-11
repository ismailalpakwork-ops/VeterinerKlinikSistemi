using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinikSistemi.DTOs;

/// <summary>
/// Admin, veteriner kaydı oluştururken/düzenlerken aynı anda "Veteriner" rolünde yeni bir
/// giriş hesabı açmak isterse kullanılır. Hesap ve veteriner kaydı tek transaction'da oluşturulur.
/// </summary>
public record NewVetAccountDto(
    [property: Required(ErrorMessage = "Hesap e-postası zorunludur.")]
    [property: EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
    [property: StringLength(100)]
    string Email,

    [property: Required(ErrorMessage = "Hesap şifresi zorunludur.")]
    [property: StringLength(100, MinimumLength = 6, ErrorMessage = "Şifre en az 6 karakter olmalıdır.")]
    string Password);
