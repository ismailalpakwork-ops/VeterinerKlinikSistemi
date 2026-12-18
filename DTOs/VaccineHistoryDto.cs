namespace VeterinerKlinikSistemi.DTOs;

/// <summary>Aşı kaydı (geçmiş): uygulanan aşı, tarih, sonraki doz ve uygulayan hekim.</summary>
public record VaccineRecordDto(
    int Id,
    string VaccineName,
    DateOnly AppliedDate,
    DateOnly? NextDueDate,
    string? VeterinarianName,
    string? Notes);

/// <summary>Bir hayvanın aşı geçmişi (tüm kayıtlar, yeniden eskiye) ve yaklaşan/gecikmiş dozları.</summary>
public record PetVaccineHistoryDto(
    int PetId,
    string PetName,
    string Species,
    List<VaccineRecordDto> History,
    List<VaccineScheduleItemDto> Upcoming);
