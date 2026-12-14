using VeterinerKlinikSistemi.Models.Entities;

namespace VeterinerKlinikSistemi.DTOs;

/// <summary>
/// Uygun veteriner arama ölçütleri. Hizmet ve tarih zorunludur; klinik ve saat isteğe bağlı daraltmadır.
/// </summary>
public class AvailableVeterinarianQuery
{
    public int ServiceItemId { get; set; }
    public DateOnly Date { get; set; }
    public int? ClinicId { get; set; }

    /// <summary>Verilirse yalnızca tam bu saatte başlayan boş aralığı olan veterinerler döner.</summary>
    public TimeOnly? Time { get; set; }
}

/// <summary>Seçilen gün ve hizmet için en az bir boş (çakışmasız) aralığı olan veteriner.</summary>
public record AvailableVeterinarian(Veterinarian Veterinarian, ServiceItem Service, List<TimeSlotDto> Slots);
