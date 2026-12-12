using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinikSistemi.DTOs;

/// <summary>
/// Veterinerin tamamlanan randevuya girdiği muayene kaydı. Randevu Id'si formdan değil
/// rotadan gelir; sahiplik ve durum kontrolü Service katmanında yapılır.
/// </summary>
public class ExaminationDto
{
    [Required(ErrorMessage = "Muayene notu zorunludur.")]
    [StringLength(2000, MinimumLength = 5, ErrorMessage = "Muayene notu 5-2000 karakter olmalıdır.")]
    [Display(Name = "Muayene Notu")]
    public string? ExaminationNotes { get; set; }

    [Required(ErrorMessage = "Teşhis zorunludur.")]
    [StringLength(500, ErrorMessage = "Teşhis en fazla 500 karakter olabilir.")]
    [Display(Name = "Teşhis")]
    public string? Diagnosis { get; set; }

    [StringLength(1000, ErrorMessage = "Tedavi özeti en fazla 1000 karakter olabilir.")]
    [Display(Name = "Tedavi Özeti")]
    public string? Treatment { get; set; }
}
