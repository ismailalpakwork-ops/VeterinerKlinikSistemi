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
        var query = await ScopedAppointmentsAsync();
        return await ApplyFilter(query, filter ?? new AppointmentFilter())
            .AsNoTracking()
            .IncludeDetails()
            .OrderBy(a => a.StartTime)
            .ToListAsync();
    }

    private static IQueryable<Appointment> ApplyFilter(IQueryable<Appointment> query, AppointmentFilter filter)
    {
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
        return query;
    }

    public async Task<ServiceResult<Appointment>> GetByIdAsync(int id)
    {
        var query = await ScopedAppointmentsAsync();
        var appointment = await query
            .AsNoTracking()
            .IncludeDetails()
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
    private Task<bool> HasPetConflictAsync(int petId, DateTime start, DateTime end, int? excludeAppointmentId = null) =>
        _context.Appointments.AnyAsync(a =>
            a.PetId == petId &&
            a.Status != AppointmentStatus.IptalEdildi &&
            (excludeAppointmentId == null || a.Id != excludeAppointmentId) &&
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

    public async Task<ServiceResult<List<AvailableVeterinarian>>> FindAvailableVeterinariansAsync(AvailableVeterinarianQuery query)
    {
        var service = await _context.ServiceItems
            .AsNoTracking()
            .Include(s => s.Clinic)
            .FirstOrDefaultAsync(s => s.Id == query.ServiceItemId);
        if (service is null || !service.IsActive || service.Clinic is null || !service.Clinic.IsActive)
            return ServiceResult<List<AvailableVeterinarian>>.NotFound("Hizmet bulunamadı veya şu an verilmiyor.");

        if (query.ClinicId is not null && query.ClinicId != service.ClinicId)
            return ServiceResult<List<AvailableVeterinarian>>.Invalid("Seçilen hizmet bu klinikte verilmiyor.");

        var today = DateOnly.FromDateTime(DateTime.Today);
        if (query.Date < today)
            return ServiceResult<List<AvailableVeterinarian>>.Invalid("Geçmiş bir tarih için arama yapılamaz.");
        if (query.Date > today.AddDays(MaxDaysInAdvance))
            return ServiceResult<List<AvailableVeterinarian>>.Invalid($"En fazla {MaxDaysInAdvance} gün sonrası için randevu alınabilir.");

        // Adaylar: hizmeti verebilen, aktif ve kliniği aktif veterinerler (hizmetle aynı klinikte).
        // Her aday için müsait saat hesabı tek kaynaktan (GetAvailableSlotsAsync) yapılır:
        // mesai ∩ klinik saatleri, geçmiş saatler ve mevcut randevularla çakışma kontrolü.
        var candidates = await _veterinarianService.GetBookableForServiceAsync(service.Id);
        var result = new List<AvailableVeterinarian>();

        foreach (var vet in candidates)
        {
            var slots = await GetAvailableSlotsAsync(vet.Id, service.Id, query.Date);
            if (!slots.Succeeded)
                continue;

            var matching = slots.Data!
                .Where(s => query.Time is null || TimeOnly.FromDateTime(s.Start) == query.Time)
                .ToList();

            if (matching.Count > 0)
                result.Add(new AvailableVeterinarian(vet, service, matching));
        }

        // En erken boş saati olan veteriner önce gelir.
        var ordered = result
            .OrderBy(r => r.Slots[0].Start)
            .ThenBy(r => r.Veterinarian.FullName)
            .ToList();

        return ServiceResult<List<AvailableVeterinarian>>.Success(ordered);
    }

    // ================================================================ Oluşturma

    public async Task<ServiceResult<Appointment>> CreateAsync(AppointmentCreateDto dto)
    {
        var userId = _currentUser.UserId;
        if (userId is null || !(_currentUser.IsAdmin || _currentUser.IsMember))
            return ServiceResult<Appointment>.Forbidden("Randevuyu yalnızca hayvan sahibi üyeler veya yönetici oluşturabilir.");

        // Admin herhangi bir hayvana, üye yalnızca kendi hayvanına randevu alabilir.
        var pets = _currentUser.IsAdmin ? _context.Pets : _context.Pets.Where(p => p.OwnerId == userId);
        var appointment = await CreateCoreAsync(dto, pets);
        return appointment.Succeeded ? await GetByIdAsync(appointment.Data!.Id) : appointment;
    }

    public async Task<ServiceResult<Appointment>> CreateOwnerAppointmentAsync(AppointmentCreateDto dto)
    {
        var userId = _currentUser.UserId;
        if (userId is null)
            return ServiceResult<Appointment>.Forbidden("Randevu almak için giriş yapmalısınız.");

        // Rol ne olursa olsun yalnızca kullanıcının sahibi olduğu hayvanlar seçilebilir.
        var appointment = await CreateCoreAsync(dto, _context.Pets.Where(p => p.OwnerId == userId));
        return appointment.Succeeded ? await GetOwnerAppointmentByIdAsync(appointment.Data!.Id) : appointment;
    }

    /// <summary>
    /// Randevu oluşturmanın ortak iş kuralları. <paramref name="allowedPets"/>, çağıranın randevu
    /// alabileceği hayvanlardır; kapsam dışındaki PetId için NotFound döner (IDOR).
    /// </summary>
    private async Task<ServiceResult<Appointment>> CreateCoreAsync(AppointmentCreateDto dto, IQueryable<Pet> allowedPets)
    {
        var validation = EntityValidator.Validate(dto);
        if (!validation.Succeeded)
            return ServiceResult<Appointment>.From(validation);

        // 1) Sahiplik: hayvan çağıranın kapsamında mı?
        if (!await allowedPets.AnyAsync(p => p.Id == dto.PetId))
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
            Price = lookup.Data.Service.Price,
            Status = AppointmentStatus.Beklemede,
            Notes = string.IsNullOrWhiteSpace(dto.Notes) ? null : dto.Notes.Trim()
        };

        _context.Appointments.Add(appointment);
        await _context.SaveChangesAsync();
        await transaction.CommitAsync();

        _logger.LogInformation(
            "Randevu oluşturuldu: #{Id} Veteriner={VetId} {Start:g}-{End:t}",
            appointment.Id, appointment.VeterinarianId, start, end);

        return ServiceResult<Appointment>.Success(appointment);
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

    // ================================================================ Veteriner paneli

    private const string NotLinkedToVeterinarian =
        "Hesabınız bir veteriner kaydına bağlı değil. Lütfen yönetici ile iletişime geçiniz.";

    /// <summary>
    /// Veteriner paneli kapsamı: yalnızca giriş yapan hekimin kendi randevuları.
    /// Genel kapsamdan (ScopedAppointmentsAsync) farklı olarak Admin'e veya hayvan sahibine
    /// genişlemez; hekim hesabı bir veteriner kaydına bağlı değilse VetId null döner.
    /// </summary>
    private async Task<(int? VetId, IQueryable<Appointment> Query)> VetScopeAsync()
    {
        var vetId = _currentUser.IsVeterinarian
            ? await _veterinarianService.GetCurrentVeterinarianIdAsync()
            : null;

        var query = vetId is null
            ? _context.Appointments.Where(_ => false)
            : _context.Appointments.Where(a => a.VeterinarianId == vetId);

        return (vetId, query);
    }

    /// <summary>Hekimin kendi randevusunu değişiklik için (tracked) yükler; değilse NotFound.</summary>
    private async Task<ServiceResult<Appointment>> LoadMyVetAppointmentForUpdateAsync(int id)
    {
        var (vetId, query) = await VetScopeAsync();
        if (vetId is null)
            return ServiceResult<Appointment>.Forbidden(NotLinkedToVeterinarian);

        var appointment = await query.FirstOrDefaultAsync(a => a.Id == id);
        return appointment is null
            ? ServiceResult<Appointment>.NotFound(AppointmentNotFound)
            : ServiceResult<Appointment>.Success(appointment);
    }

    public async Task<ServiceResult<List<Appointment>>> GetMyVetAppointmentsAsync(AppointmentFilter? filter = null)
    {
        var (vetId, query) = await VetScopeAsync();
        if (vetId is null)
            return ServiceResult<List<Appointment>>.Forbidden(NotLinkedToVeterinarian);

        filter ??= new AppointmentFilter();
        filter.VeterinarianId = null; // Kapsam zaten hekimin kendisi; dışarıdan başka hekim seçilemez.

        var list = await ApplyFilter(query, filter)
            .AsNoTracking()
            .IncludeDetails()
            .OrderBy(a => a.StartTime)
            .ToListAsync();

        return ServiceResult<List<Appointment>>.Success(list);
    }

    public async Task<ServiceResult<Appointment>> GetMyVetAppointmentByIdAsync(int id)
    {
        var (vetId, query) = await VetScopeAsync();
        if (vetId is null)
            return ServiceResult<Appointment>.Forbidden(NotLinkedToVeterinarian);

        var appointment = await query
            .AsNoTracking()
            .IncludeDetails()
            .FirstOrDefaultAsync(a => a.Id == id);

        return appointment is null
            ? ServiceResult<Appointment>.NotFound(AppointmentNotFound)
            : ServiceResult<Appointment>.Success(appointment);
    }

    public async Task<ServiceResult<VetDashboardDto>> GetMyVetDashboardAsync()
    {
        var (vetId, query) = await VetScopeAsync();
        if (vetId is null)
            return ServiceResult<VetDashboardDto>.Forbidden(NotLinkedToVeterinarian);

        var vet = await _veterinarianService.GetByIdAsync(vetId.Value);
        if (vet is null)
            return ServiceResult<VetDashboardDto>.Forbidden(NotLinkedToVeterinarian);

        var now = DateTime.Now;
        var today = DateTime.Today;
        var tomorrow = today.AddDays(1);

        // Sayılar tek sorguda gruplanmadan, okunabilirlik için ayrı LINQ sorgularıyla hesaplanır.
        var dto = new VetDashboardDto
        {
            Veterinarian = vet,
            TodayCount = await query.CountAsync(a =>
                a.StartTime >= today && a.StartTime < tomorrow && a.Status != AppointmentStatus.IptalEdildi),
            PendingCount = await query.CountAsync(a => a.Status == AppointmentStatus.Beklemede && a.StartTime > now),
            UpcomingConfirmedCount = await query.CountAsync(a => a.Status == AppointmentStatus.Onaylandi && a.StartTime > now),
            AwaitingCompletionCount = await query.CountAsync(a => a.Status == AppointmentStatus.Onaylandi && a.StartTime <= now),
            AwaitingExaminationCount = await query.CountAsync(a =>
                a.Status == AppointmentStatus.Tamamlandi && a.ExaminationNotes == null),
            TodayAppointments = await query
                .AsNoTracking()
                .IncludeDetails()
                .Where(a => a.StartTime >= today && a.StartTime < tomorrow)
                .OrderBy(a => a.StartTime)
                .ToListAsync(),
            PendingAppointments = await query
                .AsNoTracking()
                .IncludeDetails()
                .Where(a => a.Status == AppointmentStatus.Beklemede && a.StartTime > now)
                .OrderBy(a => a.StartTime)
                .Take(5)
                .ToListAsync()
        };

        return ServiceResult<VetDashboardDto>.Success(dto);
    }

    public async Task<ServiceResult> ConfirmAsync(int id) =>
        await ConfirmCoreAsync(await LoadMyVetAppointmentForUpdateAsync(id));

    public async Task<ServiceResult> RejectAsync(int id, string? reason)
    {
        reason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
        if (reason is { Length: > 300 })
            return ServiceResult.Invalid("İptal gerekçesi en fazla 300 karakter olabilir.");

        return await RejectCoreAsync(await LoadMyVetAppointmentForUpdateAsync(id), reason);
    }

    public async Task<ServiceResult> CompleteAsync(int id) =>
        await CompleteCoreAsync(await LoadMyVetAppointmentForUpdateAsync(id));

    // ---------------------------------------------------------------- Admin paneli

    /// <summary>Admin tüm randevuları değiştirebilir; geçiş kuralları veteriner paneliyle aynıdır.</summary>
    private async Task<ServiceResult<Appointment>> LoadForAdminUpdateAsync(int id)
    {
        if (!_currentUser.IsAdmin)
            return ServiceResult<Appointment>.Forbidden("Bu işlem yalnızca yönetici içindir.");

        var appointment = await _context.Appointments.FirstOrDefaultAsync(a => a.Id == id);
        return appointment is null
            ? ServiceResult<Appointment>.NotFound(AppointmentNotFound)
            : ServiceResult<Appointment>.Success(appointment);
    }

    public async Task<ServiceResult> AdminConfirmAsync(int id) =>
        await ConfirmCoreAsync(await LoadForAdminUpdateAsync(id));

    public async Task<ServiceResult> AdminRejectAsync(int id, string? reason)
    {
        reason = reason?.Trim();
        if (string.IsNullOrEmpty(reason) || reason.Length < 3)
            return ServiceResult.Invalid("Yönetici iptalinde gerekçe zorunludur (en az 3 karakter).");
        if (reason.Length > 300)
            return ServiceResult.Invalid("İptal gerekçesi en fazla 300 karakter olabilir.");

        return await RejectCoreAsync(await LoadForAdminUpdateAsync(id), reason);
    }

    public async Task<ServiceResult> AdminCompleteAsync(int id) =>
        await CompleteCoreAsync(await LoadForAdminUpdateAsync(id));

    /// <summary>
    /// Yönetici randevuyu düzenler (veteriner, hizmet, zaman, not). Randevu oluşturmadaki kuralların
    /// aynısı uygulanır: hekim hizmeti veriyor mu, çalışma saati içinde mi, çakışma var mı (randevunun
    /// kendisi hariç). Veteriner veya zaman değişirse yeni saat hekimin onayına sunulmak üzere
    /// randevu "Beklemede" durumuna alınır. Hizmet değişirse ücret yeni hizmetin ücreti olur.
    /// </summary>
    public async Task<ServiceResult> AdminUpdateAsync(int id, AppointmentUpdateDto dto)
    {
        var validation = EntityValidator.Validate(dto);
        if (!validation.Succeeded)
            return validation;

        var load = await LoadForAdminUpdateAsync(id);
        if (!load.Succeeded)
            return load;

        var appointment = load.Data!;
        if (appointment.Status is not (AppointmentStatus.Beklemede or AppointmentStatus.Onaylandi))
            return ServiceResult.Invalid("Yalnızca bekleyen veya onaylanmış randevular düzenlenebilir.");

        if (appointment.StartTime <= DateTime.Now)
            return ServiceResult.Invalid("Saati gelmiş veya geçmiş bir randevu düzenlenemez.");

        var lookup = await LoadVetAndServiceAsync(dto.VeterinarianId, dto.ServiceItemId);
        if (!lookup.Succeeded)
            return lookup;

        var raw = dto.StartTime!.Value;
        var start = new DateTime(raw.Year, raw.Month, raw.Day, raw.Hour, raw.Minute, 0, DateTimeKind.Unspecified);
        var end = start.AddMinutes(lookup.Data!.Service.DurationMinutes);

        if (start <= DateTime.Now)
            return ServiceResult.Invalid("Randevu geçmiş bir zamana taşınamaz.");

        if (start.Date > DateTime.Today.AddDays(MaxDaysInAdvance))
            return ServiceResult.Invalid($"En fazla {MaxDaysInAdvance} gün sonrasına randevu verilebilir.");

        if (!await _veterinarianService.IsWithinWorkingHoursAsync(dto.VeterinarianId, start, end))
            return ServiceResult.Invalid(
                $"Seçilen saat ({start:dd.MM.yyyy HH:mm}-{end:HH:mm}) veterinerin çalışma saatleri dışında.");

        await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);

        if (await HasConflictAsync(dto.VeterinarianId, start, end, excludeAppointmentId: id))
            return ServiceResult.Conflict(
                $"Veterinerin {start:dd.MM.yyyy HH:mm}-{end:HH:mm} aralığında başka bir randevusu var. Lütfen başka bir saat seçiniz.");

        if (await HasPetConflictAsync(appointment.PetId, start, end, excludeAppointmentId: id))
            return ServiceResult.Conflict("Bu hayvanın aynı saat aralığında başka bir randevusu var.");

        var rescheduled = appointment.VeterinarianId != dto.VeterinarianId || appointment.StartTime != start;
        if (appointment.ServiceItemId != dto.ServiceItemId)
            appointment.Price = lookup.Data.Service.Price;

        appointment.VeterinarianId = dto.VeterinarianId;
        appointment.ServiceItemId = dto.ServiceItemId;
        appointment.StartTime = start;
        appointment.EndTime = end;
        appointment.Notes = string.IsNullOrWhiteSpace(dto.Notes) ? null : dto.Notes.Trim();
        if (rescheduled)
            appointment.Status = AppointmentStatus.Beklemede;

        await _context.SaveChangesAsync();
        await transaction.CommitAsync();

        _logger.LogInformation("Randevu yönetici tarafından düzenlendi: #{Id} Veteriner={VetId} {Start:g}-{End:t}",
            id, appointment.VeterinarianId, start, end);
        return ServiceResult.Success();
    }

    // ---------------------------------------------------------------- Ortak durum geçişleri

    private async Task<ServiceResult> ConfirmCoreAsync(ServiceResult<Appointment> load)
    {
        if (!load.Succeeded)
            return load;

        var appointment = load.Data!;
        if (appointment.Status != AppointmentStatus.Beklemede)
            return ServiceResult.Invalid("Yalnızca 'Beklemede' durumundaki randevular onaylanabilir.");

        if (appointment.StartTime <= DateTime.Now)
            return ServiceResult.Invalid("Saati geçmiş bir randevu onaylanamaz. Bu randevuyu reddedebilirsiniz.");

        // Bekleyen randevu oluşturulurken zaten çakışma kontrolünden geçtiği ve iptal edilmemiş
        // randevular saati dolu saydığı için onaylama yeni bir çakışma doğuramaz.
        appointment.Status = AppointmentStatus.Onaylandi;
        await _context.SaveChangesAsync();

        _logger.LogInformation("Randevu onaylandı: #{Id} Veteriner={VetId}", appointment.Id, appointment.VeterinarianId);
        return ServiceResult.Success();
    }

    private async Task<ServiceResult> RejectCoreAsync(ServiceResult<Appointment> load, string? reason)
    {
        if (!load.Succeeded)
            return load;

        var appointment = load.Data!;
        if (appointment.Status is not (AppointmentStatus.Beklemede or AppointmentStatus.Onaylandi))
            return ServiceResult.Invalid("Tamamlanmış veya zaten iptal edilmiş bir randevu reddedilemez.");

        appointment.Status = AppointmentStatus.IptalEdildi;
        appointment.CancellationReason = reason;
        await _context.SaveChangesAsync();

        _logger.LogInformation("Randevu iptal edildi/reddedildi: #{Id} Veteriner={VetId} Admin={IsAdmin}",
            appointment.Id, appointment.VeterinarianId, _currentUser.IsAdmin);
        return ServiceResult.Success();
    }

    private async Task<ServiceResult> CompleteCoreAsync(ServiceResult<Appointment> load)
    {
        if (!load.Succeeded)
            return load;

        var appointment = load.Data!;
        if (appointment.Status != AppointmentStatus.Onaylandi)
            return ServiceResult.Invalid("Yalnızca onaylanmış randevular 'Tamamlandı' olarak işaretlenebilir.");

        if (appointment.StartTime > DateTime.Now)
            return ServiceResult.Invalid("Randevu saati gelmeden 'Tamamlandı' olarak işaretlenemez.");

        appointment.Status = AppointmentStatus.Tamamlandi;
        await _context.SaveChangesAsync();
        return ServiceResult.Success();
    }

    public async Task<ServiceResult> SaveExaminationAsync(int id, ExaminationDto dto)
    {
        var validation = EntityValidator.Validate(dto);
        if (!validation.Succeeded)
            return validation;

        var load = await LoadMyVetAppointmentForUpdateAsync(id);
        if (!load.Succeeded)
            return load;

        var appointment = load.Data!;
        if (appointment.Status != AppointmentStatus.Tamamlandi)
            return ServiceResult.Invalid("Muayene kaydı yalnızca 'Tamamlandı' durumundaki randevulara girilebilir.");

        appointment.ExaminationNotes = dto.ExaminationNotes!.Trim();
        appointment.Diagnosis = dto.Diagnosis!.Trim();
        appointment.Treatment = string.IsNullOrWhiteSpace(dto.Treatment) ? null : dto.Treatment.Trim();
        appointment.ExaminedAt = DateTime.Now;
        await _context.SaveChangesAsync();

        _logger.LogInformation("Muayene kaydı girildi: Randevu #{Id} Veteriner={VetId}", id, appointment.VeterinarianId);
        return ServiceResult.Success();
    }

    // ================================================================ Üye paneli (hayvan sahibi)

    /// <summary>Kullanıcının kendi hayvanlarına ait randevular (rolden bağımsız).</summary>
    private IQueryable<Appointment> OwnerScope()
    {
        var userId = _currentUser.UserId;
        return userId is null
            ? _context.Appointments.Where(_ => false)
            : _context.Appointments.Where(a => a.Pet!.OwnerId == userId);
    }

    public Task<List<Appointment>> GetOwnerAppointmentsAsync(AppointmentFilter? filter = null) =>
        ApplyFilter(OwnerScope(), filter ?? new AppointmentFilter())
            .AsNoTracking()
            .IncludeDetails()
            .OrderByDescending(a => a.StartTime)
            .ToListAsync();

    public async Task<ServiceResult<Appointment>> GetOwnerAppointmentByIdAsync(int id)
    {
        var appointment = await OwnerScope()
            .AsNoTracking()
            .IncludeDetails()
            .FirstOrDefaultAsync(a => a.Id == id);

        return appointment is null
            ? ServiceResult<Appointment>.NotFound(AppointmentNotFound)
            : ServiceResult<Appointment>.Success(appointment);
    }

    public async Task<OwnerDashboardDto> GetOwnerDashboardAsync()
    {
        var query = OwnerScope();
        var now = DateTime.Now;
        var userId = _currentUser.UserId;

        return new OwnerDashboardDto
        {
            PetCount = userId is null ? 0 : await _context.Pets.CountAsync(p => p.OwnerId == userId),
            PendingCount = await query.CountAsync(a => a.Status == AppointmentStatus.Beklemede && a.StartTime > now),
            UpcomingConfirmedCount = await query.CountAsync(a => a.Status == AppointmentStatus.Onaylandi && a.StartTime > now),
            CompletedCount = await query.CountAsync(a => a.Status == AppointmentStatus.Tamamlandi),
            UpcomingAppointments = await query
                .AsNoTracking()
                .IncludeDetails()
                .Where(a => a.StartTime > now &&
                            (a.Status == AppointmentStatus.Beklemede || a.Status == AppointmentStatus.Onaylandi))
                .OrderBy(a => a.StartTime)
                .Take(5)
                .ToListAsync(),
            RecentExaminations = await query
                .AsNoTracking()
                .IncludeDetails()
                .Where(a => a.Status == AppointmentStatus.Tamamlandi && a.Diagnosis != null)
                .OrderByDescending(a => a.StartTime)
                .Take(3)
                .ToListAsync()
        };
    }

    public async Task<ServiceResult> CancelOwnerAppointmentAsync(int id, string? reason)
    {
        reason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
        if (reason is { Length: > OwnerCancelReasonMaxLength })
            return ServiceResult.Invalid($"İptal nedeni en fazla {OwnerCancelReasonMaxLength} karakter olabilir.");

        var appointment = await OwnerScope().FirstOrDefaultAsync(a => a.Id == id);
        if (appointment is null)
            return ServiceResult.NotFound(AppointmentNotFound);

        if (appointment.Status is not (AppointmentStatus.Beklemede or AppointmentStatus.Onaylandi))
            return ServiceResult.Invalid("Yalnızca bekleyen veya onaylanmış randevular iptal edilebilir.");

        if (appointment.StartTime <= DateTime.Now)
            return ServiceResult.Invalid("Saati gelmiş veya geçmiş bir randevu iptal edilemez.");

        // İptal edilen randevu çakışma hesabından düşer; saat başka hastalar için tekrar boşalır.
        appointment.Status = AppointmentStatus.IptalEdildi;
        appointment.CancellationReason = reason is null
            ? "Hayvan sahibi tarafından iptal edildi."
            : $"Hayvan sahibi tarafından iptal edildi: {reason}";
        await _context.SaveChangesAsync();

        _logger.LogInformation("Randevu hayvan sahibi tarafından iptal edildi: #{Id}", id);
        return ServiceResult.Success();
    }

    /// <summary>"Hayvan sahibi tarafından iptal edildi: " ön eki ile birlikte 300 karakter sınırına sığar.</summary>
    public const int OwnerCancelReasonMaxLength = 250;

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

internal static class AppointmentQueryExtensions
{
    /// <summary>Listeleme/detay ekranlarında gereken ilişkili kayıtlar (hayvan + sahibi, veteriner + klinik, hizmet).</summary>
    public static IQueryable<Appointment> IncludeDetails(this IQueryable<Appointment> query) =>
        query
            .Include(a => a.Pet!).ThenInclude(p => p.Owner)
            .Include(a => a.Veterinarian!).ThenInclude(v => v.Clinic)
            .Include(a => a.ServiceItem);
}
