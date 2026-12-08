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
    public Pet? Pet { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Veteriner seçiniz.")]
    [Display(Name = "Veteriner")]
    public int VeterinarianId { get; set; }

    [ValidateNever]
    public Veterinarian? Veterinarian { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Hizmet seçiniz.")]
    [Display(Name = "Hizmet")]
    public int ServiceItemId { get; set; }

    [ValidateNever]
    public ServiceItem? ServiceItem { get; set; }

    [DataType(DataType.DateTime)]
    [Display(Name = "Başlangıç")]
    public DateTime StartTime { get; set; }

    [DataType(DataType.DateTime)]
    [Display(Name = "Bitiş")]
    public DateTime EndTime { get; set; }

    [EnumDataType(typeof(AppointmentStatus), ErrorMessage = "Geçerli bir durum seçiniz.")]
    [Display(Name = "Durum")]
    public AppointmentStatus Status { get; set; } = AppointmentStatus.Beklemede;

    [StringLength(500, ErrorMessage = "Şikayet/not en fazla 500 karakter olabilir.")]
    [Display(Name = "Şikayet / Not")]
    public string? Notes { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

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
