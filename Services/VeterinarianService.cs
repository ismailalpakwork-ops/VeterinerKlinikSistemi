using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikSistemi.Data;
using VeterinerKlinikSistemi.DTOs;
using VeterinerKlinikSistemi.Models;
using VeterinerKlinikSistemi.Models.Entities;

namespace VeterinerKlinikSistemi.Services;

public class VeterinarianService : IVeterinarianService
{
    private readonly ApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;
    private readonly UserManager<ApplicationUser> _userManager;

    private const string AvailabilityNotFound = "Çalışma saati kaydı bulunamadı.";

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

    public Task<List<Veterinarian>> GetAllAsync(int? clinicId = null, bool onlyActive = false, int? serviceItemId = null) =>
        _context.Veterinarians
            .AsNoTracking()
            .Include(v => v.Clinic)
            .Include(v => v.User)
            .Include(v => v.ServiceItems.OrderBy(s => s.Name))
            .Where(v => clinicId == null || v.ClinicId == clinicId)
            .Where(v => !onlyActive || (v.IsActive && v.Clinic!.IsActive))
            .Where(v => serviceItemId == null || v.ServiceItems.Any(s => s.Id == serviceItemId))
            .OrderBy(v => v.FullName)
            .AsSplitQuery()
            .ToListAsync();

    public Task<Veterinarian?> GetByIdAsync(int id) =>
        _context.Veterinarians
            .AsNoTracking()
            .Include(v => v.Clinic)
            .Include(v => v.User)
            .Include(v => v.ServiceItems.OrderBy(s => s.Name))
            .Include(v => v.Availabilities.OrderBy(a => a.DayOfWeek).ThenBy(a => a.StartTime))
            .AsSplitQuery()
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

    public async Task<Veterinarian?> GetCurrentVeterinarianAsync()
    {
        var vetId = await GetCurrentVeterinarianIdAsync();
        return vetId is null ? null : await GetByIdAsync(vetId.Value);
    }

    // ---------------------------------------------------------------- CRUD (Admin)

    public async Task<ServiceResult<Veterinarian>> CreateAsync(
        Veterinarian veterinarian,
        IReadOnlyCollection<int>? serviceItemIds = null,
        NewVetAccountDto? newAccount = null)
    {
        if (!_currentUser.IsAdmin)
            return ServiceResult<Veterinarian>.Forbidden();

        var check = await ValidateAsync(veterinarian, newAccount);
        if (!check.Succeeded)
            return ServiceResult<Veterinarian>.From(check);

        var services = await LoadClinicServicesAsync(veterinarian.ClinicId, serviceItemIds ?? []);
        if (!services.Succeeded)
            return ServiceResult<Veterinarian>.From(services);

        // Yeni hesap açma + veteriner kaydı tek transaction: biri başarısız olursa ikisi de geri alınır.
        // (UserManager aynı istek kapsamındaki DbContext'i kullandığı için transaction'a dahildir.)
        await using var transaction = await _context.Database.BeginTransactionAsync();

        var userId = await ResolveUserIdAsync(veterinarian, newAccount);
        if (!userId.Succeeded)
            return ServiceResult<Veterinarian>.From(userId);

        var entity = new Veterinarian
        {
            FullName = veterinarian.FullName.Trim(),
            Specialization = Specializations.Normalize(veterinarian.Specialization),
            Phone = veterinarian.Phone?.Trim(),
            Email = veterinarian.Email?.Trim(),
            IsActive = veterinarian.IsActive,
            ClinicId = veterinarian.ClinicId,
            UserId = userId.Data,
            ServiceItems = services.Data!
        };

        _context.Veterinarians.Add(entity);
        await _context.SaveChangesAsync();
        await transaction.CommitAsync();
        return ServiceResult<Veterinarian>.Success(entity);
    }

    public async Task<ServiceResult> UpdateAsync(
        Veterinarian veterinarian,
        IReadOnlyCollection<int>? serviceItemIds = null,
        NewVetAccountDto? newAccount = null)
    {
        if (!_currentUser.IsAdmin)
            return ServiceResult.Forbidden();

        var entity = await _context.Veterinarians
            .Include(v => v.ServiceItems)
            .FirstOrDefaultAsync(v => v.Id == veterinarian.Id);
        if (entity is null)
            return ServiceResult.NotFound("Veteriner bulunamadı.");

        var check = await ValidateAsync(veterinarian, newAccount);
        if (!check.Succeeded)
            return check;

        List<ServiceItem>? newServices = null;
        if (serviceItemIds is not null)
        {
            var services = await LoadClinicServicesAsync(veterinarian.ClinicId, serviceItemIds);
            if (!services.Succeeded)
                return services;
            newServices = services.Data;
        }

        await using var transaction = await _context.Database.BeginTransactionAsync();

        var userId = await ResolveUserIdAsync(veterinarian, newAccount);
        if (!userId.Succeeded)
            return userId;

        entity.FullName = veterinarian.FullName.Trim();
        entity.Specialization = Specializations.Normalize(veterinarian.Specialization);
        entity.Phone = veterinarian.Phone?.Trim();
        entity.Email = veterinarian.Email?.Trim();
        entity.IsActive = veterinarian.IsActive;
        entity.ClinicId = veterinarian.ClinicId;
        entity.UserId = userId.Data;

        if (newServices is not null)
        {
            entity.ServiceItems.Clear();
            foreach (var service in newServices)
                entity.ServiceItems.Add(service);
        }
        else
        {
            // Klinik değiştiyse eski kliniğin hizmetleri veterinerden çıkarılır.
            foreach (var service in entity.ServiceItems.Where(s => s.ClinicId != entity.ClinicId).ToList())
                entity.ServiceItems.Remove(service);
        }

        await _context.SaveChangesAsync();
        await transaction.CommitAsync();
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

        // Çalışma saatleri ve hizmet eşleştirmeleri cascade ile silinir; bağlı giriş hesabı silinmez.
        _context.Veterinarians.Remove(entity);
        await _context.SaveChangesAsync();
        return ServiceResult.Success();
    }

    public async Task<List<UserAccountOptionDto>> GetLinkableUserAccountsAsync(int? veterinarianId = null)
    {
        // Kullanıcı e-postaları kişisel veridir; yalnızca Admin listeleyebilir.
        if (!_currentUser.IsAdmin)
            return [];

        var vetUsers = await _userManager.GetUsersInRoleAsync(AppRoles.Veteriner);
        var linkedUserIds = (await _context.Veterinarians
                .Where(v => v.UserId != null && (veterinarianId == null || v.Id != veterinarianId))
                .Select(v => v.UserId!)
                .ToListAsync())
            .ToHashSet();

        return vetUsers
            .Where(u => !linkedUserIds.Contains(u.Id))
            .OrderBy(u => u.FullName)
            .Select(u => new UserAccountOptionDto(u.Id, u.FullName, u.Email ?? u.UserName ?? string.Empty))
            .ToList();
    }

    public Task<List<Veterinarian>> GetBookableForServiceAsync(int serviceItemId) =>
        _context.Veterinarians
            .AsNoTracking()
            .Include(v => v.Clinic)
            .Where(v => v.IsActive && v.Clinic!.IsActive)
            .Where(v => v.ServiceItems.Any(s => s.Id == serviceItemId && s.IsActive && s.ClinicId == v.ClinicId))
            .OrderBy(v => v.FullName)
            .ToListAsync();

    public Task<bool> CanProvideServiceAsync(int veterinarianId, int serviceItemId) =>
        _context.Veterinarians
            .Where(v => v.Id == veterinarianId)
            .AnyAsync(v => v.ServiceItems.Any(s => s.Id == serviceItemId));

    private async Task<ServiceResult> ValidateAsync(Veterinarian veterinarian, NewVetAccountDto? newAccount)
    {
        // Çoklu uzmanlık "A, B" biçiminde saklanır; uzunluk (100) kontrolü standart biçim üzerinden yapılır.
        veterinarian.Specialization = Specializations.Normalize(veterinarian.Specialization);

        var validation = EntityValidator.Validate(veterinarian);
        if (!validation.Succeeded)
            return validation;

        if (!await _context.Clinics.AnyAsync(c => c.Id == veterinarian.ClinicId))
            return ServiceResult.Invalid("Seçilen klinik bulunamadı.");

        if (newAccount is not null)
        {
            var accountValidation = EntityValidator.Validate(newAccount);
            if (!accountValidation.Succeeded)
                return accountValidation;

            if (await _userManager.FindByEmailAsync(newAccount.Email.Trim()) is not null)
                return ServiceResult.Conflict($"'{newAccount.Email.Trim()}' e-postası ile kayıtlı bir hesap zaten var. Listeden mevcut hesabı seçebilirsiniz.");

            return ServiceResult.Success();
        }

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

    /// <summary>Seçilen hizmetleri yükler; hepsi var olmalı ve veterinerin kliniğine ait olmalıdır.</summary>
    private async Task<ServiceResult<List<ServiceItem>>> LoadClinicServicesAsync(int clinicId, IReadOnlyCollection<int> serviceItemIds)
    {
        var ids = serviceItemIds.Distinct().ToList();
        if (ids.Count == 0)
            return ServiceResult<List<ServiceItem>>.Success([]);

        var services = await _context.ServiceItems.Where(s => ids.Contains(s.Id)).ToListAsync();
        if (services.Count != ids.Count)
            return ServiceResult<List<ServiceItem>>.Invalid("Seçilen hizmetlerden biri bulunamadı.");

        if (services.Any(s => s.ClinicId != clinicId))
            return ServiceResult<List<ServiceItem>>.Invalid("Veteriner yalnızca çalıştığı kliniğin hizmetlerini verebilir.");

        return ServiceResult<List<ServiceItem>>.Success(services);
    }

    /// <summary>Kayda bağlanacak hesap Id'si: yeni hesap istendiyse oluşturulur, yoksa seçilen hesap kullanılır.</summary>
    private async Task<ServiceResult<string?>> ResolveUserIdAsync(Veterinarian veterinarian, NewVetAccountDto? newAccount)
    {
        if (newAccount is null)
            return ServiceResult<string?>.Success(
                string.IsNullOrWhiteSpace(veterinarian.UserId) ? null : veterinarian.UserId);

        var email = newAccount.Email.Trim();
        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FullName = veterinarian.FullName.Trim(),
            PhoneNumber = string.IsNullOrWhiteSpace(veterinarian.Phone) ? null : veterinarian.Phone.Trim(),
            EmailConfirmed = true
        };

        var created = await _userManager.CreateAsync(user, newAccount.Password);
        if (!created.Succeeded)
            return ServiceResult<string?>.Invalid(created.Errors.Select(e => e.Description));

        var role = await _userManager.AddToRoleAsync(user, AppRoles.Veteriner);
        if (!role.Succeeded)
            return ServiceResult<string?>.Invalid(role.Errors.Select(e => e.Description));

        return ServiceResult<string?>.Success(user.Id);
    }

    // ---------------------------------------------------------------- Çalışma saatleri

    public Task<List<VetAvailability>> GetAvailabilitiesAsync(int veterinarianId) =>
        _context.VetAvailabilities
            .AsNoTracking()
            .Where(a => a.VeterinarianId == veterinarianId)
            .OrderBy(a => a.DayOfWeek).ThenBy(a => a.StartTime)
            .ToListAsync();

    public Task<List<VetAvailability>> GetAllAvailabilitiesAsync(int? veterinarianId = null) =>
        _context.VetAvailabilities
            .AsNoTracking()
            .Include(a => a.Veterinarian!).ThenInclude(v => v.Clinic)
            .Where(a => veterinarianId == null || a.VeterinarianId == veterinarianId)
            .OrderBy(a => a.Veterinarian!.FullName)
            // Pazartesi ilk, Pazar son gelecek şekilde sıralama.
            .ThenBy(a => a.DayOfWeek == DayOfWeek.Sunday ? 7 : (int)a.DayOfWeek)
            .ThenBy(a => a.StartTime)
            .ToListAsync();

    public async Task<ServiceResult<VetAvailability>> GetAvailabilityByIdAsync(int availabilityId)
    {
        var entity = await _context.VetAvailabilities
            .AsNoTracking()
            .Include(a => a.Veterinarian!).ThenInclude(v => v.Clinic)
            .FirstOrDefaultAsync(a => a.Id == availabilityId);

        // Başka bir veterinerin kaydı ise "yok" gibi davranılır (IDOR).
        if (entity is null || !await CanManageVeterinarianAsync(entity.VeterinarianId))
            return ServiceResult<VetAvailability>.NotFound(AvailabilityNotFound);

        return ServiceResult<VetAvailability>.Success(entity);
    }

    public async Task<ServiceResult<VetAvailability>> AddAvailabilityAsync(VetAvailability availability)
    {
        if (!await CanManageVeterinarianAsync(availability.VeterinarianId))
            return ServiceResult<VetAvailability>.Forbidden();

        var check = await ValidateAvailabilityAsync(availability);
        if (!check.Succeeded)
            return ServiceResult<VetAvailability>.From(check);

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

    public async Task<ServiceResult> UpdateAvailabilityAsync(VetAvailability availability)
    {
        var entity = await _context.VetAvailabilities.FindAsync(availability.Id);
        if (entity is null || !await CanManageVeterinarianAsync(entity.VeterinarianId))
            return ServiceResult.NotFound(AvailabilityNotFound);

        // Kaydı başka bir veterinere taşımak da aynı yetkiyi gerektirir.
        if (!await CanManageVeterinarianAsync(availability.VeterinarianId))
            return ServiceResult.Forbidden();

        var check = await ValidateAvailabilityAsync(availability);
        if (!check.Succeeded)
            return check;

        entity.VeterinarianId = availability.VeterinarianId;
        entity.DayOfWeek = availability.DayOfWeek;
        entity.StartTime = availability.StartTime;
        entity.EndTime = availability.EndTime;

        await _context.SaveChangesAsync();
        return ServiceResult.Success();
    }

    public async Task<ServiceResult> RemoveAvailabilityAsync(int availabilityId)
    {
        var entity = await _context.VetAvailabilities.FindAsync(availabilityId);

        // Başka bir veterinerin kaydı ise "yok" gibi davranılır (IDOR).
        if (entity is null || !await CanManageVeterinarianAsync(entity.VeterinarianId))
            return ServiceResult.NotFound(AvailabilityNotFound);

        _context.VetAvailabilities.Remove(entity);
        await _context.SaveChangesAsync();
        return ServiceResult.Success();
    }

    /// <summary>
    /// Ekleme ve güncellemede ortak kurallar: geçerli gün/saat, kliniğin açık olduğu saatler içinde olma
    /// ve aynı gün için çakışan başka bir aralık bulunmaması (güncellemede kaydın kendisi hariç).
    /// </summary>
    private async Task<ServiceResult> ValidateAvailabilityAsync(VetAvailability availability)
    {
        var validation = EntityValidator.Validate(availability);
        if (!validation.Succeeded)
            return validation;

        if (!Enum.IsDefined(availability.DayOfWeek))
            return ServiceResult.Invalid("Geçerli bir gün seçiniz.");

        var vet = await _context.Veterinarians
            .AsNoTracking()
            .Include(v => v.Clinic)
            .FirstOrDefaultAsync(v => v.Id == availability.VeterinarianId);
        if (vet is null)
            return ServiceResult.NotFound("Veteriner bulunamadı.");

        var clinic = vet.Clinic!;
        if (availability.StartTime < clinic.OpeningTime || availability.EndTime > clinic.ClosingTime)
            return ServiceResult.Invalid(
                $"Çalışma saati kliniğin açık olduğu saatler ({clinic.OpeningTime:HH\\:mm}-{clinic.ClosingTime:HH\\:mm}) içinde olmalıdır.");

        // Aynı gün için çakışan iki çalışma aralığı tanımlanamaz (projedeki tek çakışma kuralı).
        var sameDay = await _context.VetAvailabilities
            .AsNoTracking()
            .Where(a => a.VeterinarianId == availability.VeterinarianId &&
                        a.DayOfWeek == availability.DayOfWeek &&
                        a.Id != availability.Id)
            .ToListAsync();

        if (sameDay.Any(a => TimeRange.Overlaps(availability.StartTime, availability.EndTime, a.StartTime, a.EndTime)))
            return ServiceResult.Conflict("Bu veteriner için aynı günde çakışan bir çalışma aralığı zaten tanımlı.");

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
