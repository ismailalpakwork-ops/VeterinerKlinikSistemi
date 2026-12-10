using VeterinerKlinikSistemi.Models.Entities;

namespace VeterinerKlinikSistemi.DTOs;

/// <summary>
/// Randevu listeleme filtresi. Filtre ne olursa olsun sonuçlar önce kullanıcının
/// yetki kapsamına (kendi hayvanları / kendi hastaları) daraltılır.
/// </summary>
public class AppointmentFilter
{
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }
    public AppointmentStatus? Status { get; set; }
    public int? VeterinarianId { get; set; }
    public int? PetId { get; set; }
    public int? ClinicId { get; set; }

    /// <summary>true ise yalnızca şu andan sonraki randevular döner.</summary>
    public bool OnlyUpcoming { get; set; }
}
