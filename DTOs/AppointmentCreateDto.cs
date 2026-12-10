using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinikSistemi.DTOs;

/// <summary>
/// Randevu oluşturma isteği (MVC formu, REST API ve MCP "randevu_olustur" aracı ortak kullanır).
/// Bitiş saati, durum ve sahiplik bilgisi istemciden ALINMAZ; Service katmanında belirlenir.
/// </summary>
public class AppointmentCreateDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Hayvan seçiniz.")]
    [Display(Name = "Hayvan")]
    public int PetId { get; set; }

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
