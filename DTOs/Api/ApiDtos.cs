using System.ComponentModel.DataAnnotations;
using VeterinerKlinikSistemi.Models;
using VeterinerKlinikSistemi.Models.Entities;

namespace VeterinerKlinikSistemi.DTOs.Api;

// REST API yanıtları. Entity'ler doğrudan dışarı verilmez: döngüsel ilişkiler (Clinic ↔ Veterinarian),
// kullanıcı hesabı bağlantısı (UserId) ve iç alanlar böylece JSON'a sızmaz.

public record ClinicDto(
    int Id,
    string Name,
    string Address,
    string Phone,
    string? Email,
    TimeOnly OpeningTime,
    TimeOnly ClosingTime);

public record ServiceItemDto(
    int Id,
    string Name,
    string? Description,
    int DurationMinutes,
    decimal Price,
    int ClinicId,
    string ClinicName);

public record ServiceSummaryDto(int Id, string Name, int DurationMinutes, decimal Price);

public record VeterinarianDto(
    int Id,
    string FullName,
    string Specialization,
    int ClinicId,
    string ClinicName,
    List<ServiceSummaryDto> Services);

public record WorkingHourDto(DayOfWeek Day, string DayName, TimeOnly Start, TimeOnly End);

public record VeterinarianDetailDto(
    int Id,
    string FullName,
    string Specialization,
    int ClinicId,
    string ClinicName,
    List<ServiceSummaryDto> Services,
    List<WorkingHourDto> WorkingHours);

public record AvailableVeterinarianDto(
    int VeterinarianId,
    string FullName,
    string Specialization,
    int ClinicId,
    string ClinicName,
    int ServiceItemId,
    string ServiceName,
    int DurationMinutes,
    DateTime FirstAvailable,
    int SlotCount,
    List<TimeSlotDto> Slots);

public record AppointmentDto(
    int Id,
    int PetId,
    string PetName,
    int VeterinarianId,
    string VeterinarianName,
    string ClinicName,
    int ServiceItemId,
    string ServiceName,
    DateTime StartTime,
    DateTime EndTime,
    int DurationMinutes,
    decimal Price,
    AppointmentStatus Status,
    string StatusName,
    string? Notes,
    string? CancellationReason,
    string? Diagnosis,
    string? Treatment);

public record PetDto(
    int Id,
    string Name,
    string Species,
    string? Breed,
    PetGender Gender,
    string GenderName,
    DateOnly? BirthDate,
    decimal? WeightKg);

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

/// <summary>Erişim belirteci (Bearer token) isteği: /api/auth/token. MCP istemcileri bu belirteçle bağlanır.</summary>
public class TokenRequestDto
{
    [Required(ErrorMessage = "E-posta zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Şifre zorunludur.")]
    public string Password { get; set; } = string.Empty;
}

/// <summary>Entity → DTO dönüşümleri. Tek yerde tutulur, tüm API controller'ları kullanır.</summary>
public static class ApiMappings
{
    public static ClinicDto ToDto(this Clinic c) =>
        new(c.Id, c.Name, c.Address, c.Phone, c.Email, c.OpeningTime, c.ClosingTime);

    public static ServiceItemDto ToDto(this ServiceItem s) =>
        new(s.Id, s.Name, s.Description, s.DurationMinutes, s.Price, s.ClinicId, s.Clinic?.Name ?? string.Empty);

    public static ServiceSummaryDto ToSummaryDto(this ServiceItem s) =>
        new(s.Id, s.Name, s.DurationMinutes, s.Price);

    public static VeterinarianDto ToDto(this Veterinarian v) =>
        new(v.Id, v.FullName, v.Specialization, v.ClinicId, v.Clinic?.Name ?? string.Empty,
            ActiveServices(v));

    public static VeterinarianDetailDto ToDetailDto(this Veterinarian v) =>
        new(v.Id, v.FullName, v.Specialization, v.ClinicId, v.Clinic?.Name ?? string.Empty,
            ActiveServices(v),
            v.Availabilities
                .OrderBy(a => a.DayOfWeek.WeekOrder()).ThenBy(a => a.StartTime)
                .Select(a => new WorkingHourDto(a.DayOfWeek, a.DayOfWeek.ToTurkish(), a.StartTime, a.EndTime))
                .ToList());

    public static AvailableVeterinarianDto ToDto(this AvailableVeterinarian a) =>
        new(a.Veterinarian.Id, a.Veterinarian.FullName, a.Veterinarian.Specialization,
            a.Veterinarian.ClinicId, a.Veterinarian.Clinic?.Name ?? string.Empty,
            a.Service.Id, a.Service.Name, a.Service.DurationMinutes,
            a.Slots[0].Start, a.Slots.Count, a.Slots);

    public static AppointmentDto ToDto(this Appointment a) =>
        new(a.Id, a.PetId, a.Pet?.Name ?? string.Empty,
            a.VeterinarianId, a.Veterinarian?.FullName ?? string.Empty, a.Veterinarian?.Clinic?.Name ?? string.Empty,
            a.ServiceItemId, a.ServiceItem?.Name ?? string.Empty,
            a.StartTime, a.EndTime, (int)(a.EndTime - a.StartTime).TotalMinutes, a.Price,
            a.Status, a.Status.GetDisplayName(),
            a.Notes, a.CancellationReason, a.Diagnosis, a.Treatment);

    public static VaccineRecordDto ToDto(this VaccineRecord r) =>
        new(r.Id, r.VaccineName, r.AppliedDate, r.NextDueDate, r.Veterinarian?.FullName, r.Notes);

    public static PetDto ToDto(this Pet p) =>
        new(p.Id, p.Name, p.Species, p.Breed, p.Gender, p.Gender.GetDisplayName(), p.BirthDate, p.WeightKg);

    private static List<ServiceSummaryDto> ActiveServices(Veterinarian v) =>
        v.ServiceItems
            .Where(s => s.IsActive)
            .OrderBy(s => s.Name)
            .Select(s => s.ToSummaryDto())
            .ToList();
}
