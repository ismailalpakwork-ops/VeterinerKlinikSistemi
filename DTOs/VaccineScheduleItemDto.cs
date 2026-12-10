namespace VeterinerKlinikSistemi.DTOs;

/// <summary>
/// Aşı takvimi satırı: bir hayvanın bir aşısının son uygulaması ve sıradaki doz tarihi.
/// </summary>
public record VaccineScheduleItemDto(
    int PetId,
    string PetName,
    string Species,
    string VaccineName,
    DateOnly LastAppliedDate,
    DateOnly NextDueDate,
    int DaysRemaining)
{
    public bool IsOverdue => DaysRemaining < 0;
}
