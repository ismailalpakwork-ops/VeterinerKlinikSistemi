using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace VeterinerKlinikSistemi.Models.Entities;

/// <summary>
/// Randevu. EndTime, seçilen hizmetin süresine göre Service katmanında hesaplanır;
/// çakışma kontrolü (aynı veteriner, kesişen zaman aralığı) da orada yapılır.
/// </summary>
public class Appointment : IValidatableObject
{
    public int Id { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Hayvan seçiniz.")]
    [Display(Name = "Hayvan")]
    public int PetId { get; set; }

    [ValidateNever]
    [Display(Name = "Hayvan")]
    public Pet? Pet { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Veteriner seçiniz.")]
    [Display(Name = "Veteriner")]
    public int VeterinarianId { get; set; }

    [ValidateNever]
    [Display(Name = "Veteriner")]
    public Veterinarian? Veterinarian { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Hizmet seçiniz.")]
    [Display(Name = "Hizmet")]
    public int ServiceItemId { get; set; }

    [ValidateNever]
    [Display(Name = "Hizmet")]
    public ServiceItem? ServiceItem { get; set; }

    [DataType(DataType.DateTime)]
    [Display(Name = "Başlangıç")]
    public DateTime StartTime { get; set; }

    [DataType(DataType.DateTime)]
    [Display(Name = "Bitiş")]
    public DateTime EndTime { get; set; }

    /// <summary>
    /// Randevu oluşturulduğu andaki hizmet ücreti (₺). Hizmetin fiyatı sonradan değişse de
    /// bu randevunun ücreti ve geçmiş ciro raporları değişmez.
    /// </summary>
    [Range(0, 1_000_000, ErrorMessage = "Ücret 0 ile 1.000.000 arasında olmalıdır.")]
    [DataType(DataType.Currency)]
    [Display(Name = "Ücret")]
    public decimal Price { get; set; }

    [EnumDataType(typeof(AppointmentStatus), ErrorMessage = "Geçerli bir durum seçiniz.")]
    [Display(Name = "Durum")]
    public AppointmentStatus Status { get; set; } = AppointmentStatus.Beklemede;

    [StringLength(500, ErrorMessage = "Şikayet/not en fazla 500 karakter olabilir.")]
    [Display(Name = "Şikayet / Not")]
    public string? Notes { get; set; }

    [Display(Name = "Oluşturulma Tarihi")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // ---------------------------------------------------------------- Veteriner tarafı

    /// <summary>Veterinerin randevuyu reddetme / iptal etme gerekçesi (opsiyonel).</summary>
    [StringLength(300, ErrorMessage = "İptal gerekçesi en fazla 300 karakter olabilir.")]
    [Display(Name = "İptal / Ret Gerekçesi")]
    public string? CancellationReason { get; set; }

    /// <summary>Muayene notu. Yalnızca "Tamamlandı" durumundaki randevuya, randevunun veterineri tarafından girilir.</summary>
    [StringLength(2000, ErrorMessage = "Muayene notu en fazla 2000 karakter olabilir.")]
    [Display(Name = "Muayene Notu")]
    public string? ExaminationNotes { get; set; }

    [StringLength(500, ErrorMessage = "Teşhis en fazla 500 karakter olabilir.")]
    [Display(Name = "Teşhis")]
    public string? Diagnosis { get; set; }

    [StringLength(1000, ErrorMessage = "Tedavi özeti en fazla 1000 karakter olabilir.")]
    [Display(Name = "Tedavi Özeti")]
    public string? Treatment { get; set; }

    /// <summary>Muayene kaydının son güncellenme zamanı (yerel saat).</summary>
    [Display(Name = "Muayene Kaydı Zamanı")]
    public DateTime? ExaminedAt { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (EndTime != default && EndTime <= StartTime)
        {
            yield return new ValidationResult(
                "Bitiş zamanı başlangıç zamanından sonra olmalıdır.",
                new[] { nameof(EndTime) });
        }
    }
}
