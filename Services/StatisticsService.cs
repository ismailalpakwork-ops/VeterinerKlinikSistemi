using Microsoft.EntityFrameworkCore;
using VeterinerKlinikSistemi.Data;
using VeterinerKlinikSistemi.DTOs;
using VeterinerKlinikSistemi.Models;
using VeterinerKlinikSistemi.Models.Entities;

namespace VeterinerKlinikSistemi.Services;

public class StatisticsService : IStatisticsService
{
    private const int TopCount = 5;

    private readonly ApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;

    public StatisticsService(ApplicationDbContext context, ICurrentUserService currentUser)
    {
        _context = context;
        _currentUser = currentUser;
    }

    public async Task<ServiceResult<StatisticsDto>> GetSummaryAsync()
    {
        if (!_currentUser.IsAdmin)
            return ServiceResult<StatisticsDto>.Forbidden("İstatistikleri yalnızca yönetici görüntüleyebilir.");

        var now = DateTime.Now;
        var today = now.Date;
        var tomorrow = today.AddDays(1);
        var monthStart = new DateTime(today.Year, today.Month, 1);
        var nextMonthStart = monthStart.AddMonths(1);

        var appointments = _context.Appointments.AsNoTracking();

        // Durum dağılımı: SQL tarafında GROUP BY, ad çevirisi bellekte (Display adı).
        var byStatus = await appointments
            .GroupBy(a => a.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync();

        var petsBySpecies = await _context.Pets
            .AsNoTracking()
            .GroupBy(p => p.Species)
            .Select(g => new { Name = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count).ThenBy(x => x.Name)
            .Select(x => new CountItemDto(x.Name, x.Count))
            .ToListAsync();

        // İptal edilen randevular "en çok tercih edilen" sıralamasına katılmaz.
        var active = appointments.Where(a => a.Status != AppointmentStatus.IptalEdildi);

        var topServices = await active
            .GroupBy(a => a.ServiceItem!.Name)
            .Select(g => new { Name = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count).ThenBy(x => x.Name)
            .Take(TopCount)
            .Select(x => new CountItemDto(x.Name, x.Count))
            .ToListAsync();

        var topVeterinarians = await active
            .GroupBy(a => a.Veterinarian!.FullName)
            .Select(g => new { Name = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count).ThenBy(x => x.Name)
            .Take(TopCount)
            .Select(x => new CountItemDto(x.Name, x.Count))
            .ToListAsync();

        var stats = new StatisticsDto
        {
            GeneratedAt = now,
            ClinicCount = await _context.Clinics.CountAsync(),
            ActiveVeterinarianCount = await _context.Veterinarians.CountAsync(v => v.IsActive),
            ActiveServiceCount = await _context.ServiceItems.CountAsync(s => s.IsActive),
            PetCount = petsBySpecies.Sum(x => x.Count),
            PetOwnerCount = await _context.Pets.Select(p => p.OwnerId).Distinct().CountAsync(),
            TotalAppointmentCount = byStatus.Sum(x => x.Count),
            TodayAppointmentCount = await active.CountAsync(a => a.StartTime >= today && a.StartTime < tomorrow),
            UpcomingAppointmentCount = await appointments.CountAsync(a =>
                a.StartTime >= now &&
                (a.Status == AppointmentStatus.Beklemede || a.Status == AppointmentStatus.Onaylandi)),
            ThisMonthAppointmentCount = await active.CountAsync(a => a.StartTime >= monthStart && a.StartTime < nextMonthStart),
            PendingAppointmentCount = await appointments.CountAsync(a =>
                a.StartTime >= now && a.Status == AppointmentStatus.Beklemede),
            VaccineRecordCount = await _context.VaccineRecords.CountAsync(),
            CompletedRevenue = await appointments
                .Where(a => a.Status == AppointmentStatus.Tamamlandi)
                .SumAsync(a => (decimal?)a.ServiceItem!.Price) ?? 0m,
            AppointmentsByStatus = Enum.GetValues<AppointmentStatus>()
                .Select(s => new CountItemDto(
                    s.GetDisplayName(),
                    byStatus.FirstOrDefault(x => x.Status == s)?.Count ?? 0))
                .ToList(),
            PetsBySpecies = petsBySpecies,
            TopServices = topServices,
            TopVeterinarians = topVeterinarians
        };

        return ServiceResult<StatisticsDto>.Success(stats);
    }
}
