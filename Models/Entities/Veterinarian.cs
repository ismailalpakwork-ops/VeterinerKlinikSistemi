using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace VeterinerKlinikSistemi.Models.Entities;

public class Veterinarian
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Ad soyad zorunludur.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Ad soyad 2-100 karakter olmalıdır.")]
    [Display(Name = "Ad Soyad")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Uzmanlık alanı zorunludur.")]
    [StringLength(Specializations.MaxStoredLength, ErrorMessage = "Uzmanlık alanları toplam en fazla 300 karakter olabilir.")]
    [Display(Name = "Uzmanlık")]
    public string Specialization { get; set; } = string.Empty;

    [Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
    [StringLength(20)]
    [Display(Name = "Telefon")]
    public string? Phone { get; set; }

    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
    [StringLength(100)]
    [Display(Name = "E-posta")]
    public string? Email { get; set; }

    [Display(Name = "Aktif mi?")]
    public bool IsActive { get; set; } = true;

    [Range(1, int.MaxValue, ErrorMessage = "Klinik seçiniz.")]
    [Display(Name = "Klinik")]
    public int ClinicId { get; set; }

    [ValidateNever]
    [Display(Name = "Klinik")]
    public Clinic? Clinic { get; set; }

    /// <summary>
    /// Veterinerin "Veteriner" rolündeki giriş hesabı (opsiyonel).
    /// Veteriner panelinde yalnızca kendi randevularını görmesi bu alanla sağlanır.
    /// </summary>
    [ValidateNever]
    public string? UserId { get; set; }

    [ValidateNever]
    [Display(Name = "Giriş Hesabı")]
    public ApplicationUser? User { get; set; }

    public ICollection<VetAvailability> Availabilities { get; set; } = new List<VetAvailability>();

    /// <summary>Veterinerin verebildiği hizmetler (çoka-çok). Randevu alınırken bu liste kontrol edilir.</summary>
    [ValidateNever]
    [Display(Name = "Verebildiği Hizmetler")]
    public ICollection<ServiceItem> ServiceItems { get; set; } = new List<ServiceItem>();
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
}
