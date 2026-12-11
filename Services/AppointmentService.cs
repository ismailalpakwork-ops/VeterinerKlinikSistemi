using System.Data;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikSistemi.Data;
using VeterinerKlinikSistemi.DTOs;
using VeterinerKlinikSistemi.Models.Entities;

namespace VeterinerKlinikSistemi.Services;

public class AppointmentService : IAppointmentService
{
    /// <summary>Müsait saat listesinde başlangıç saatleri arasındaki adım (dk).</summary>
    public const int SlotIntervalMinutes = 15;

    /// <summary>En fazla kaç gün sonrasına randevu alınabilir.</summary>
    public const int MaxDaysInAdvance = 90;

    private const string AppointmentNotFound = "Randevu bulunamadı.";

    private readonly ApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;
    private readonly IVeterinarianService _veterinarianService;
    private readonly ILogger<AppointmentService> _logger;

    public AppointmentService(
        ApplicationDbContext context,
        ICurrentUserService currentUser,
        IVeterinarianService veterinarianService,
        ILogger<AppointmentService> logger)
    {
        _context = context;
        _currentUser = currentUser;
        _veterinarianService = veterinarianService;
        _logger = logger;
    }

    // ================================================================ Yetki kapsamı (IDOR)

    /// <summary>
    /// Kullanıcının görebildiği randevular. Id ile yapılan tüm aramalar bu sorgudan geçer.
    /// </summary>
    private async Task<IQueryable<Appointment>> ScopedAppointmentsAsync()
    {
        var query = _context.Appointments.AsQueryable();

        if (_currentUser.IsAdmin)
            return query;

        var userId = _currentUser.UserId;
        if (userId is null)
            return query.Where(_ => false);

        var vetId = await _veterinarianService.GetCurrentVeterinarianIdAsync();

        return query.Where(a =>
            a.Pet!.OwnerId == userId ||
            (vetId != null && a.VeterinarianId == vetId));
    }

    // ================================================================ Okuma

    public async Task<List<Appointment>> GetAppointmentsAsync(AppointmentFilter? filter = null)
    {
        filter ??= new AppointmentFilter();
        var query = await ScopedAppointmentsAsync();

        if (filter.From is not null)
            query = query.Where(a => a.StartTime >= filter.From);
        if (filter.To is not null)
            query = query.Where(a => a.StartTime < filter.To);
        if (filter.OnlyUpcoming)
        {
            var now = DateTime.Now;
            query = query.Where(a => a.StartTime >= now);
        }
        if (filter.Status is not null)
            query = query.Where(a => a.Status == filter.Status);
        if (filter.VeterinarianId is not null)
            query = query.Where(a => a.VeterinarianId == filter.VeterinarianId);
        if (filter.PetId is not null)
            query = query.Where(a => a.PetId == filter.PetId);
        if (filter.ClinicId is not null)
            query = query.Where(a => a.Veterinarian!.ClinicId == filter.ClinicId);

        return await query
            .AsNoTracking()
            .Include(a => a.Pet!).ThenInclude(p => p.Owner)
            .Include(a => a.Veterinarian!).ThenInclude(v => v.Clinic)
            .Include(a => a.ServiceItem)
            .OrderBy(a => a.StartTime)
            .ToListAsync();
    }

    public async Task<ServiceResult<Appointment>> GetByIdAsync(int id)
    {
        var query = await ScopedAppointmentsAsync();
        var appointment = await query
            .AsNoTracking()
            .Include(a => a.Pet!).ThenInclude(p => p.Owner)
            .Include(a => a.Veterinarian!).ThenInclude(v => v.Clinic)
            .Include(a => a.ServiceItem)
            .FirstOrDefaultAsync(a => a.Id == id);

        return appointment is null
            ? ServiceResult<Appointment>.NotFound(AppointmentNotFound)
            : ServiceResult<Appointment>.Success(appointment);
    }

    // ================================================================ Müsaitlik ve çakışma

    public async Task<bool> HasConflictAsync(int veterinarianId, DateTime start, DateTime end, int? excludeAppointmentId = null)
    {
        // Çakışma kuralı: NewStart < ExistingEnd && NewEnd > ExistingStart
        // (TimeRange.Overlaps ile aynı ifade; EF Core'un SQL'e çevirebilmesi için burada açık yazıldı.)
        return await _context.Appointments.AnyAsync(a =>
            a.VeterinarianId == veterinarianId &&
            a.Status != AppointmentStatus.IptalEdildi &&
            (excludeAppointmentId == null || a.Id != excludeAppointmentId) &&
            start < a.EndTime &&
            end > a.StartTime);
    }

    /// <summary>Aynı hayvanın aynı anda iki farklı randevusu olmasını engeller.</summary>
    private Task<bool> HasPetConflictAsync(int petId, DateTime start, DateTime end) =>
        _context.Appointments.AnyAsync(a =>
            a.PetId == petId &&
            a.Status != AppointmentStatus.IptalEdildi &&
            start < a.EndTime &&
            end > a.StartTime);

    public async Task<ServiceResult<List<TimeSlotDto>>> GetAvailableSlotsAsync(int veterinarianId, int serviceItemId, DateOnly date)
    {
        var lookup = await LoadVetAndServiceAsync(veterinarianId, serviceItemId);
        if (!lookup.Succeeded)
            return ServiceResult<List<TimeSlotDto>>.From(lookup);

        var today = DateOnly.FromDateTime(DateTime.Today);
        if (date < today || date > today.AddDays(MaxDaysInAdvance))
            return ServiceResult<List<TimeSlotDto>>.Success([]);

        var duration = TimeSpan.FromMinutes(lookup.Data!.Service.DurationMinutes);
        var windows = await _veterinarianService.GetWorkingWindowsAsync(veterinarianId, date);
        if (windows.Count == 0)
            return ServiceResult<List<TimeSlotDto>>.Success([]);

        var dayStart = date.ToDateTime(TimeOnly.MinValue);
        var dayEnd = dayStart.AddDays(1);

        // O günün dolu aralıkları tek sorguda çekilir, kontrol bellekte yapılır.
        var busy = await _context.Appointments
            .AsNoTracking()
            .Where(a => a.VeterinarianId == veterinarianId &&
                        a.Status != AppointmentStatus.IptalEdildi &&
                        a.StartTime < dayEnd && a.EndTime > dayStart)
            .Select(a => new { a.StartTime, a.EndTime })
            .ToListAsync();

        var now = DateTime.Now;
        var step = TimeSpan.FromMinutes(SlotIntervalMinutes);
        var slots = new List<TimeSlotDto>();

        foreach (var window in windows)
        {
            var windowEnd = date.ToDateTime(window.End);
            for (var start = date.ToDateTime(window.Start); start + duration <= windowEnd; start += step)
            {
                var end = start + duration;
                if (start <= now)
                    continue;

                if (!busy.Any(b => TimeRange.Overlaps(start, end, b.StartTime, b.EndTime)))
                    slots.Add(new TimeSlotDto(start, end));
            }
        }

        return ServiceResult<List<TimeSlotDto>>.Success(slots);
    }

    // ================================================================ Oluşturma

    public async Task<ServiceResult<Appointment>> CreateAsync(AppointmentCreateDto dto)
    {
        var userId = _currentUser.UserId;
        if (userId is null || !(_currentUser.IsAdmin || _currentUser.IsMember))
            return ServiceResult<Appointment>.Forbidden("Randevuyu yalnızca hayvan sahibi üyeler veya yönetici oluşturabilir.");

        var validation = EntityValidator.Validate(dto);
        if (!validation.Succeeded)
            return ServiceResult<Appointment>.From(validation);

        // 1) Sahiplik: üye yalnızca kendi hayvanına randevu alabilir (IDOR).
        var petExists = await _context.Pets.AnyAsync(p =>
            p.Id == dto.PetId && (_currentUser.IsAdmin || p.OwnerId == userId));
        if (!petExists)
            return ServiceResult<Appointment>.NotFound("Hayvan bulunamadı.");

        // 2) Veteriner ve hizmet aktif mi, aynı klinikte mi?
        var lookup = await LoadVetAndServiceAsync(dto.VeterinarianId, dto.ServiceItemId);
        if (!lookup.Succeeded)
            return ServiceResult<Appointment>.From(lookup);

        // 3) Zaman hesabı: saniyeler atılır, bitiş = başlangıç + hizmet süresi.
        var raw = dto.StartTime!.Value;
        var start = new DateTime(raw.Year, raw.Month, raw.Day, raw.Hour, raw.Minute, 0, DateTimeKind.Unspecified);
        var end = start.AddMinutes(lookup.Data!.Service.DurationMinutes);

        if (start <= DateTime.Now)
            return ServiceResult<Appointment>.Invalid("Geçmiş bir zamana randevu alınamaz.");

        if (start.Date > DateTime.Today.AddDays(MaxDaysInAdvance))
            return ServiceResult<Appointment>.Invalid($"En fazla {MaxDaysInAdvance} gün sonrasına randevu alınabilir.");

        // 4) Veterinerin çalışma saatleri (ve klinik saatleri) içinde mi?
        if (!await _veterinarianService.IsWithinWorkingHoursAsync(dto.VeterinarianId, start, end))
            return ServiceResult<Appointment>.Invalid(
                $"Seçilen saat ({start:dd.MM.yyyy HH:mm}-{end:HH:mm}) veterinerin çalışma saatleri dışında.");

        // 5) Çakışma kontrolü + kayıt tek bir Serializable transaction içinde yapılır.
        //    Böylece aynı anda gelen iki istek aynı boş saati birlikte "boş" görüp
        //    çift randevu oluşturamaz (ikinci istek ilkinin kilidini bekler).
        await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);

        if (await HasConflictAsync(dto.VeterinarianId, start, end))
            return ServiceResult<Appointment>.Conflict(
                $"Veterinerin {start:dd.MM.yyyy HH:mm}-{end:HH:mm} aralığında başka bir randevusu var. Lütfen başka bir saat seçiniz.");

        if (await HasPetConflictAsync(dto.PetId, start, end))
            return ServiceResult<Appointment>.Conflict("Bu hayvanın aynı saat aralığında başka bir randevusu var.");

        var appointment = new Appointment
        {
            PetId = dto.PetId,
            VeterinarianId = dto.VeterinarianId,
            ServiceItemId = dto.ServiceItemId,
            StartTime = start,
            EndTime = end,
            Status = AppointmentStatus.Beklemede,
            Notes = string.IsNullOrWhiteSpace(dto.Notes) ? null : dto.Notes.Trim()
        };

        _context.Appointments.Add(appointment);
        await _context.SaveChangesAsync();
        await transaction.CommitAsync();

        _logger.LogInformation(
            "Randevu oluşturuldu: #{Id} Veteriner={VetId} {Start:g}-{End:t}",
            appointment.Id, appointment.VeterinarianId, start, end);

        return await GetByIdAsync(appointment.Id);
    }

    // ================================================================ Durum yönetimi

    public async Task<ServiceResult> UpdateStatusAsync(int id, AppointmentStatus newStatus)
    {
        if (!Enum.IsDefined(newStatus))
            return ServiceResult.Invalid("Geçersiz randevu durumu.");

        var query = await ScopedAppointmentsAsync();
        var appointment = await query.FirstOrDefaultAsync(a => a.Id == id);
        if (appointment is null)
            return ServiceResult.NotFound(AppointmentNotFound);

        var permission = await CheckTransitionAsync(appointment, newStatus);
        if (!permission.Succeeded)
            return permission;

        appointment.Status = newStatus;
        await _context.SaveChangesAsync();
        return ServiceResult.Success();
    }

    public Task<ServiceResult> CancelAsync(int id) => UpdateStatusAsync(id, AppointmentStatus.IptalEdildi);

    /// <summary>
    /// Durum geçiş kuralları:
    ///  - Tamamlandı / İptal Edildi son durumlardır, değiştirilemez; Beklemede'ye geri dönülemez.
    ///  - Uye: yalnızca kendi ileri tarihli randevusunu iptal edebilir.
    ///  - Veteriner: kendi randevusunu onaylar, iptal eder veya tamamlar.
    ///  - Admin: tüm randevularda aynı geçişleri yapabilir.
    ///  - "Tamamlandı" yalnızca randevu saati geldikten sonra verilebilir.
    /// </summary>
    private async Task<ServiceResult> CheckTransitionAsync(Appointment appointment, AppointmentStatus newStatus)
    {
        var current = appointment.Status;

        if (current == newStatus)
            return ServiceResult.Invalid("Randevu zaten bu durumda.");

        if (current is AppointmentStatus.Tamamlandi or AppointmentStatus.IptalEdildi)
            return ServiceResult.Invalid("Tamamlanmış veya iptal edilmiş randevunun durumu değiştirilemez.");

        if (newStatus == AppointmentStatus.Beklemede)
            return ServiceResult.Invalid("Randevu tekrar 'Beklemede' durumuna alınamaz.");

        var vetId = await _veterinarianService.GetCurrentVeterinarianIdAsync();
        var isStaff = _currentUser.IsAdmin || (vetId != null && appointment.VeterinarianId == vetId);

        if (!isStaff)
        {
            // Kapsam sorgusu sayesinde buraya yalnızca hayvanın sahibi ulaşabilir.
            if (newStatus != AppointmentStatus.IptalEdildi)
                return ServiceResult.Forbidden("Üyeler randevularını yalnızca iptal edebilir.");

            if (appointment.StartTime <= DateTime.Now)
                return ServiceResult.Invalid("Saati geçmiş bir randevu iptal edilemez.");
        }

        if (newStatus == AppointmentStatus.Tamamlandi && appointment.StartTime > DateTime.Now)
            return ServiceResult.Invalid("Randevu saati gelmeden 'Tamamlandı' olarak işaretlenemez.");

        return ServiceResult.Success();
    }

    public async Task<ServiceResult> DeleteAsync(int id)
    {
        if (!_currentUser.IsAdmin)
            return ServiceResult.Forbidden("Randevu kaydını yalnızca yönetici silebilir. Üyeler randevularını iptal edebilir.");

        var appointment = await _context.Appointments.FindAsync(id);
        if (appointment is null)
            return ServiceResult.NotFound(AppointmentNotFound);

        _context.Appointments.Remove(appointment);
        await _context.SaveChangesAsync();
        return ServiceResult.Success();
    }

    // ================================================================ Yardımcılar

    private sealed record VetServicePair(Veterinarian Veterinarian, ServiceItem Service);

    private async Task<ServiceResult<VetServicePair>> LoadVetAndServiceAsync(int veterinarianId, int serviceItemId)
    {
        var vet = await _context.Veterinarians
            .AsNoTracking()
            .Include(v => v.Clinic)
            .FirstOrDefaultAsync(v => v.Id == veterinarianId);
        if (vet is null || !vet.IsActive || vet.Clinic is null || !vet.Clinic.IsActive)
            return ServiceResult<VetServicePair>.NotFound("Veteriner bulunamadı veya şu an randevu kabul etmiyor.");

        var service = await _context.ServiceItems
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == serviceItemId);
        if (service is null || !service.IsActive)
            return ServiceResult<VetServicePair>.NotFound("Hizmet bulunamadı veya şu an verilmiyor.");

        if (service.ClinicId != vet.ClinicId)
            return ServiceResult<VetServicePair>.Invalid("Seçilen hizmet, veterinerin çalıştığı klinikte verilmiyor.");

        // Admin panelinde veterinere atanan hizmetler dışında randevu alınamaz.
        if (!await _veterinarianService.CanProvideServiceAsync(veterinarianId, serviceItemId))
            return ServiceResult<VetServicePair>.Invalid($"{vet.FullName} '{service.Name}' hizmetini vermiyor. Lütfen başka bir veteriner seçiniz.");

        return ServiceResult<VetServicePair>.Success(new VetServicePair(vet, service));
    }
}
