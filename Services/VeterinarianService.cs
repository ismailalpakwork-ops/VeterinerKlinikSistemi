using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikSistemi.Data;
using VeterinerKlinikSistemi.Models;
using VeterinerKlinikSistemi.Models.Entities;

namespace VeterinerKlinikSistemi.Services;

public class VeterinarianService : IVeterinarianService
{
    private readonly ApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;
    private readonly UserManager<ApplicationUser> _userManager;

    // Aynı istek içinde tekrar tekrar sorgulanmaması için önbellek.
    private int? _currentVetId;
    private bool _currentVetResolved;

    public VeterinarianService(
        ApplicationDbContext context,
        ICurrentUserService currentUser,
        UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _currentUser = currentUser;
        _userManager = userManager;
    }

    public Task<List<Veterinarian>> GetAllAsync(int? clinicId = null, bool onlyActive = false) =>
        _context.Veterinarians
            .AsNoTracking()
            .Include(v => v.Clinic)
            .Where(v => clinicId == null || v.ClinicId == clinicId)
            .Where(v => !onlyActive || (v.IsActive && v.Clinic!.IsActive))
            .OrderBy(v => v.FullName)
            .ToListAsync();

    public Task<Veterinarian?> GetByIdAsync(int id) =>
        _context.Veterinarians
            .AsNoTracking()
            .Include(v => v.Clinic)
            .Include(v => v.Availabilities.OrderBy(a => a.DayOfWeek).ThenBy(a => a.StartTime))
            .FirstOrDefaultAsync(v => v.Id == id);

    public async Task<int?> GetCurrentVeterinarianIdAsync()
    {
        if (_currentVetResolved)
            return _currentVetId;

        var userId = _currentUser.UserId;
        _currentVetId = userId is null || !_currentUser.IsVeterinarian
            ? null
            : await _context.Veterinarians
                .Where(v => v.UserId == userId)
                .Select(v => (int?)v.Id)
                .FirstOrDefaultAsync();

        _currentVetResolved = true;
        return _currentVetId;
    }

    // ---------------------------------------------------------------- CRUD (Admin)

    public async Task<ServiceResult<Veterinarian>> CreateAsync(Veterinarian veterinarian)
    {
        if (!_currentUser.IsAdmin)
            return ServiceResult<Veterinarian>.Forbidden();

        var check = await ValidateAsync(veterinarian);
        if (!check.Succeeded)
            return ServiceResult<Veterinarian>.From(check);

        var entity = new Veterinarian
        {
            FullName = veterinarian.FullName.Trim(),
            Specialization = veterinarian.Specialization.Trim(),
            Phone = veterinarian.Phone?.Trim(),
            Email = veterinarian.Email?.Trim(),
            IsActive = veterinarian.IsActive,
            ClinicId = veterinarian.ClinicId,
            UserId = string.IsNullOrWhiteSpace(veterinarian.UserId) ? null : veterinarian.UserId
        };

        _context.Veterinarians.Add(entity);
        await _context.SaveChangesAsync();
        return ServiceResult<Veterinarian>.Success(entity);
    }

    public async Task<ServiceResult> UpdateAsync(Veterinarian veterinarian)
    {
        if (!_currentUser.IsAdmin)
            return ServiceResult.Forbidden();

        var entity = await _context.Veterinarians.FindAsync(veterinarian.Id);
        if (entity is null)
            return ServiceResult.NotFound("Veteriner bulunamadı.");

        var check = await ValidateAsync(veterinarian);
        if (!check.Succeeded)
            return check;

        entity.FullName = veterinarian.FullName.Trim();
        entity.Specialization = veterinarian.Specialization.Trim();
        entity.Phone = veterinarian.Phone?.Trim();
        entity.Email = veterinarian.Email?.Trim();
        entity.IsActive = veterinarian.IsActive;
        entity.ClinicId = veterinarian.ClinicId;
        entity.UserId = string.IsNullOrWhiteSpace(veterinarian.UserId) ? null : veterinarian.UserId;

        await _context.SaveChangesAsync();
        return ServiceResult.Success();
    }

    public async Task<ServiceResult> DeleteAsync(int id)
    {
        if (!_currentUser.IsAdmin)
            return ServiceResult.Forbidden();

        var entity = await _context.Veterinarians.FindAsync(id);
        if (entity is null)
            return ServiceResult.NotFound("Veteriner bulunamadı.");

        if (await _context.Appointments.AnyAsync(a => a.VeterinarianId == id) ||
            await _context.VaccineRecords.AnyAsync(r => r.VeterinarianId == id))
        {
            return ServiceResult.Conflict(
                "Bu veterinere ait randevu veya aşı kaydı var. Geçmişi korumak için silmek yerine pasif yapabilirsiniz.");
        }

        _context.Veterinarians.Remove(entity); // Çalışma saatleri cascade ile silinir.
        await _context.SaveChangesAsync();
        return ServiceResult.Success();
    }

    private async Task<ServiceResult> ValidateAsync(Veterinarian veterinarian)
    {
        var validation = EntityValidator.Validate(veterinarian);
        if (!validation.Succeeded)
            return validation;

        if (!await _context.Clinics.AnyAsync(c => c.Id == veterinarian.ClinicId))
            return ServiceResult.Invalid("Seçilen klinik bulunamadı.");

        if (string.IsNullOrWhiteSpace(veterinarian.UserId))
            return ServiceResult.Success();

        // Giriş hesabı bağlanacaksa: kullanıcı var olmalı, Veteriner rolünde olmalı
        // ve başka bir veteriner kaydına bağlı olmamalı.
        var user = await _userManager.FindByIdAsync(veterinarian.UserId);
        if (user is null)
            return ServiceResult.Invalid("Bağlanacak kullanıcı hesabı bulunamadı.");

        if (!await _userManager.IsInRoleAsync(user, AppRoles.Veteriner))
            return ServiceResult.Invalid("Bağlanacak kullanıcı hesabı 'Veteriner' rolünde olmalıdır.");

        if (await _context.Veterinarians.AnyAsync(v => v.UserId == veterinarian.UserId && v.Id != veterinarian.Id))
            return ServiceResult.Conflict("Bu kullanıcı hesabı zaten başka bir veterinere bağlı.");

        return ServiceResult.Success();
    }

    // ---------------------------------------------------------------- Çalışma saatleri

    public Task<List<VetAvailability>> GetAvailabilitiesAsync(int veterinarianId) =>
        _context.VetAvailabilities
            .AsNoTracking()
            .Where(a => a.VeterinarianId == veterinarianId)
            .OrderBy(a => a.DayOfWeek).ThenBy(a => a.StartTime)
            .ToListAsync();

    public async Task<ServiceResult<VetAvailability>> AddAvailabilityAsync(VetAvailability availability)
    {
        if (!await CanManageVeterinarianAsync(availability.VeterinarianId))
            return ServiceResult<VetAvailability>.Forbidden();

        var validation = EntityValidator.Validate(availability);
        if (!validation.Succeeded)
            return ServiceResult<VetAvailability>.From(validation);

        var vet = await _context.Veterinarians
            .AsNoTracking()
            .Include(v => v.Clinic)
            .FirstOrDefaultAsync(v => v.Id == availability.VeterinarianId);
        if (vet is null)
            return ServiceResult<VetAvailability>.NotFound("Veteriner bulunamadı.");

        var clinic = vet.Clinic!;
        if (availability.StartTime < clinic.OpeningTime || availability.EndTime > clinic.ClosingTime)
            return ServiceResult<VetAvailability>.Invalid(
                $"Çalışma saati kliniğin açık olduğu saatler ({clinic.OpeningTime:HH\\:mm}-{clinic.ClosingTime:HH\\:mm}) içinde olmalıdır.");

        // Aynı gün için çakışan iki çalışma aralığı tanımlanamaz (aynı çakışma kuralı).
        var sameDay = await _context.VetAvailabilities
            .AsNoTracking()
            .Where(a => a.VeterinarianId == availability.VeterinarianId && a.DayOfWeek == availability.DayOfWeek)
            .ToListAsync();

        if (sameDay.Any(a => TimeRange.Overlaps(availability.StartTime, availability.EndTime, a.StartTime, a.EndTime)))
            return ServiceResult<VetAvailability>.Conflict("Bu gün için çakışan bir çalışma aralığı zaten tanımlı.");

        var entity = new VetAvailability
        {
            VeterinarianId = availability.VeterinarianId,
            DayOfWeek = availability.DayOfWeek,
            StartTime = availability.StartTime,
            EndTime = availability.EndTime
        };

        _context.VetAvailabilities.Add(entity);
        await _context.SaveChangesAsync();
        return ServiceResult<VetAvailability>.Success(entity);
    }

    public async Task<ServiceResult> RemoveAvailabilityAsync(int availabilityId)
    {
        var entity = await _context.VetAvailabilities.FindAsync(availabilityId);
        if (entity is null)
            return ServiceResult.NotFound("Çalışma saati kaydı bulunamadı.");

        // Başka bir veterinerin kaydı ise "yok" gibi davranılır (IDOR).
        if (!await CanManageVeterinarianAsync(entity.VeterinarianId))
            return ServiceResult.NotFound("Çalışma saati kaydı bulunamadı.");

        _context.VetAvailabilities.Remove(entity);
        await _context.SaveChangesAsync();
        return ServiceResult.Success();
    }

    public async Task<List<TimeWindow>> GetWorkingWindowsAsync(int veterinarianId, DateOnly date)
    {
        var vet = await _context.Veterinarians
            .AsNoTracking()
            .Include(v => v.Clinic)
            .FirstOrDefaultAsync(v => v.Id == veterinarianId);

        if (vet is null || !vet.IsActive || vet.Clinic is null || !vet.Clinic.IsActive)
            return [];

        var day = date.DayOfWeek;
        var availabilities = await _context.VetAvailabilities
            .AsNoTracking()
            .Where(a => a.VeterinarianId == veterinarianId && a.DayOfWeek == day)
            .OrderBy(a => a.StartTime)
            .ToListAsync();

        // Veterinerin mesaisi ile kliniğin açık olduğu saatlerin kesişimi alınır.
        var windows = new List<TimeWindow>();
        foreach (var a in availabilities)
        {
            var start = a.StartTime > vet.Clinic.OpeningTime ? a.StartTime : vet.Clinic.OpeningTime;
            var end = a.EndTime < vet.Clinic.ClosingTime ? a.EndTime : vet.Clinic.ClosingTime;
            if (start < end)
                windows.Add(new TimeWindow(start, end));
        }

        return windows;
    }

    public async Task<bool> IsWithinWorkingHoursAsync(int veterinarianId, DateTime start, DateTime end)
    {
        // Randevu gece yarısını aşamaz ve en az bir dakika sürmelidir.
        if (end <= start || start.Date != end.Date)
            return false;

        var windows = await GetWorkingWindowsAsync(veterinarianId, DateOnly.FromDateTime(start));
        var s = TimeOnly.FromDateTime(start);
        var e = TimeOnly.FromDateTime(end);

        return windows.Any(w => w.Start <= s && e <= w.End);
    }

    private async Task<bool> CanManageVeterinarianAsync(int veterinarianId)
    {
        if (_currentUser.IsAdmin)
            return true;

        var myVetId = await GetCurrentVeterinarianIdAsync();
        return myVetId is not null && myVetId == veterinarianId;
    }
}
