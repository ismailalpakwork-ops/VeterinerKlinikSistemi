using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using VeterinerKlinikSistemi.Models.Validation;

namespace VeterinerKlinikSistemi.Models.Entities;

/// <summary>
/// Veterinerin haftalık çalışma aralığı (ör. Pazartesi 09:00-17:00).
/// Müsait saat hesabı bu kayıtlar ve mevcut randevular üzerinden yapılır.
/// </summary>
public class VetAvailability
{
    public int Id { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Veteriner seçiniz.")]
    [Display(Name = "Veteriner")]
    public int VeterinarianId { get; set; }

    [ValidateNever]
    [Display(Name = "Veteriner")]
    public Veterinarian? Veterinarian { get; set; }

    [EnumDataType(typeof(DayOfWeek), ErrorMessage = "Geçerli bir gün seçiniz.")]
    [Display(Name = "Gün")]
    public DayOfWeek DayOfWeek { get; set; }

    [Display(Name = "Başlangıç Saati")]
    public TimeOnly StartTime { get; set; }

    [TimeAfter(nameof(StartTime), ErrorMessage = "Bitiş saati başlangıç saatinden sonra olmalıdır.")]
    [Display(Name = "Bitiş Saati")]
    public TimeOnly EndTime { get; set; }
}
