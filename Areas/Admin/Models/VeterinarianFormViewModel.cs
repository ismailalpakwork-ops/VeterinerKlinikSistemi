using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;
using VeterinerKlinikSistemi.DTOs;
using VeterinerKlinikSistemi.Models;
using VeterinerKlinikSistemi.Models.Entities;

namespace VeterinerKlinikSistemi.Areas.Admin.Models;

/// <summary>
/// Veteriner ekleme/düzenleme formu. Veteriner alanlarının doğrulama kuralları entity'den gelir
/// (asp-for="Veterinarian.FullName"); form yalnızca hizmet seçimi ve giriş hesabı eşleştirmesini ekler.
/// </summary>
public class VeterinarianFormViewModel : IValidatableObject
{
    public Veterinarian Veterinarian { get; set; } = new();

    /// <summary>
    /// İşaretlenen uzmanlık alanları. Kayıtta Veterinarian.Specialization alanına virgülle
    /// birleştirilerek yazılır (veritabanı şeması değişmez).
    /// </summary>
    [Display(Name = "Uzmanlık Alanları")]
    public List<string> SelectedSpecializations { get; set; } = [];

    [Display(Name = "Verebildiği Hizmetler")]
    public List<int> SelectedServiceIds { get; set; } = [];

    /// <summary>İşaretliyse mevcut hesap seçmek yerine "Veteriner" rolünde yeni hesap açılır.</summary>
    [Display(Name = "Yeni giriş hesabı oluştur")]
    public bool CreateNewAccount { get; set; }

    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
    [StringLength(100)]
    [Display(Name = "Hesap E-postası")]
    public string? NewAccountEmail { get; set; }

    [StringLength(100, MinimumLength = 6, ErrorMessage = "Şifre en az 6 karakter olmalıdır.")]
    [DataType(DataType.Password)]
    [Display(Name = "Hesap Şifresi")]
    public string? NewAccountPassword { get; set; }

    // ------------------------------------------------ Form seçenekleri (POST ile gelmez)

    [ValidateNever] public IEnumerable<SelectListItem> ClinicOptions { get; set; } = [];
    [ValidateNever] public IEnumerable<SelectListItem> UserAccountOptions { get; set; } = [];
    [ValidateNever] public List<ServiceItem> AllServices { get; set; } = [];

    /// <summary>Servise gönderilecek yeni hesap bilgisi (yeni hesap istenmediyse null).</summary>
    public NewVetAccountDto? ToNewAccount() =>
        CreateNewAccount ? new NewVetAccountDto(NewAccountEmail ?? string.Empty, NewAccountPassword ?? string.Empty) : null;

    /// <summary>
    /// Formdaki işaretli uzmanlıkları entity alanına aktarır ve seçimle ilgili hata mesajını döner
    /// (yoksa null). Aynı uzunluk kuralı Service katmanında entity doğrulamasıyla da uygulanır.
    /// </summary>
    public string? ApplySpecializations()
    {
        Veterinarian.Specialization = Specializations.Join(SelectedSpecializations);
        var length = Veterinarian.Specialization.Length;

        if (length == 0)
            return "En az bir uzmanlık alanı seçiniz.";

        return length > Specializations.MaxStoredLength
            ? $"Seçilen uzmanlık alanları toplam {Specializations.MaxStoredLength} karakteri aşıyor ({length}). Lütfen daha az alan seçiniz."
            : null;
    }

    /// <summary>Düzenleme ekranı için kayıtlı metni işaretli kutulara çevirir.</summary>
    public void LoadSpecializations() =>
        SelectedSpecializations = Specializations.Split(Veterinarian.Specialization);

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!CreateNewAccount)
            yield break;

        if (string.IsNullOrWhiteSpace(NewAccountEmail))
            yield return new ValidationResult("Yeni hesap için e-posta zorunludur.", [nameof(NewAccountEmail)]);

        if (string.IsNullOrWhiteSpace(NewAccountPassword))
            yield return new ValidationResult("Yeni hesap için şifre zorunludur.", [nameof(NewAccountPassword)]);
    }
}
