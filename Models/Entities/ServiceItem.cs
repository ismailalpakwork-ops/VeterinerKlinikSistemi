using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace VeterinerKlinikSistemi.Models.Entities;

/// <summary>
/// Klinikte verilen hizmet (muayene, aşı, kısırlaştırma vb.).
/// Süre bilgisi randevu bitiş saatini ve çakışma kontrolünü belirler.
/// </summary>
public class ServiceItem
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Hizmet adı zorunludur.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Hizmet adı 2-100 karakter olmalıdır.")]
    [Display(Name = "Hizmet Adı")]
    public string Name { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "Açıklama en fazla 500 karakter olabilir.")]
    [Display(Name = "Açıklama")]
    public string? Description { get; set; }

    [Range(10, 240, ErrorMessage = "Hizmet süresi 10-240 dakika arasında olmalıdır.")]
    [Display(Name = "Süre (dk)")]
    public int DurationMinutes { get; set; } = 30;

    [Range(typeof(decimal), "0", "100000", ParseLimitsInInvariantCulture = true, ErrorMessage = "Ücret 0 ile 100.000 arasında olmalıdır.")]
    [DataType(DataType.Currency)]
    [Display(Name = "Ücret (₺)")]
    public decimal Price { get; set; }

    [Display(Name = "Aktif mi?")]
    public bool IsActive { get; set; } = true;

    [Range(1, int.MaxValue, ErrorMessage = "Klinik seçiniz.")]
    [Display(Name = "Klinik")]
    public int ClinicId { get; set; }

    [ValidateNever]
    [Display(Name = "Klinik")]
    public Clinic? Clinic { get; set; }

    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();

    /// <summary>Bu hizmeti verebilen veterinerler (çoka-çok).</summary>
    [ValidateNever]
    [Display(Name = "Veterinerler")]
    public ICollection<Veterinarian> Veterinarians { get; set; } = new List<Veterinarian>();
}
