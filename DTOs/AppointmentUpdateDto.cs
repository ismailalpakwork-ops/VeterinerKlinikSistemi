using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinikSistemi.DTOs;

/// <summary>
/// Yönetici randevu düzenleme isteği. Hayvan değiştirilemez; veteriner, hizmet, zaman ve not
/// değiştirilebilir. Bitiş saati ve ücret Service katmanında hizmetten hesaplanır.
/// </summary>
public class AppointmentUpdateDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Veteriner seçiniz.")]
    [Display(Name = "Veteriner")]
    public int VeterinarianId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Hizmet seçiniz.")]
    [Display(Name = "Hizmet")]
    public int ServiceItemId { get; set; }

    [Required(ErrorMessage = "Randevu zamanı zorunludur.")]
    [DataType(DataType.DateTime)]
    [Display(Name = "Randevu Zamanı")]
    public DateTime? StartTime { get; set; }

    [StringLength(500, ErrorMessage = "Şikayet/not en fazla 500 karakter olabilir.")]
    [Display(Name = "Şikayet / Not")]
    public string? Notes { get; set; }
}
