using VeterinerKlinikSistemi.Models.Entities;

namespace VeterinerKlinikSistemi.DTOs;

/// <summary>
/// Hayvan silme onay ekranında gösterilen özet: silme ile birlikte kaybolacak bağlı kayıtlar.
/// İleri tarihli aktif (Beklemede/Onaylandı) randevu varsa silme Service katmanında engellenir.
/// </summary>
public class PetDeletionSummaryDto
{
    public required Pet Pet { get; init; }
    public int AppointmentCount { get; init; }
    public int ActiveAppointmentCount { get; init; }
    public int VaccineRecordCount { get; init; }

    public bool HasRelatedRecords => AppointmentCount > 0 || VaccineRecordCount > 0;
    public bool CanDelete => ActiveAppointmentCount == 0;
}
