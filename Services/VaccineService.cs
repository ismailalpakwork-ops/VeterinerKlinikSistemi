using Microsoft.EntityFrameworkCore;
using VeterinerKlinikSistemi.Data;
using VeterinerKlinikSistemi.DTOs;
using VeterinerKlinikSistemi.Models.Entities;

namespace VeterinerKlinikSistemi.Services;

public class VaccineService : IVaccineService
{
    private const string PetNotFound = "Hayvan bulunamadı.";
    private const string RecordNotFound = "Aşı kaydı bulunamadı.";
    private const string StaffOnly = "Aşı kayıtlarını yalnızca veteriner hekimler ve yönetici yönetebilir.";
    private const string NotLinkedToVeterinarian =
        "Hesabınız bir veteriner kaydına bağlı değil. Lütfen yönetici ile iletişime geçiniz.";
    private const int MaxDaysAhead = 365;

    private readonly ApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;
    private readonly IPetService _petService;
    private readonly IVeterinarianService _veterinarianService;

    public VaccineService(
        ApplicationDbContext context,
        ICurrentUserService currentUser,
        IPetService petService,
        IVeterinarianService veterinarianService)
    {
        _context = context;
        _currentUser = currentUser;
        _petService = petService;
        _veterinarianService = veterinarianService;
    }

    public async Task<ServiceResult<List<VaccineRecord>>> GetByPetAsync(int petId)
    {
        if (!await _petService.CanViewAsync(petId))
            return ServiceResult<List<VaccineRecord>>.NotFound(PetNotFound);

        var records = await _context.VaccineRecords
            .AsNoTracking()
            .Include(r => r.Veterinarian)
            .Where(r => r.PetId == petId)
            .OrderByDescending(r => r.AppliedDate)
            .ToListAsync();

        return ServiceResult<List<VaccineRecord>>.Success(records);
    }

    public async Task<ServiceResult<VaccineRecord>> GetByIdAsync(int id)
    {
        var record = await _context.VaccineRecords
            .AsNoTracking()
            .Include(r => r.Pet)
            .Include(r => r.Veterinarian)
            .FirstOrDefaultAsync(r => r.Id == id);

        // Kayıt başkasının hayvanına aitse "yok" denir (IDOR).
        if (record is null || !await _petService.CanViewAsync(record.PetId))
            return ServiceResult<VaccineRecord>.NotFound(RecordNotFound);

        return ServiceResult<VaccineRecord>.Success(record);
    }

    public async Task<ServiceResult<VaccineRecord>> AddAsync(VaccineRecord record)
    {
        var scope = await ManageScopeAsync();
        if (!scope.Succeeded)
            return ServiceResult<VaccineRecord>.From(scope);

        if (!await scope.Data!.Pets.AnyAsync(p => p.Id == record.PetId))
            return ServiceResult<VaccineRecord>.NotFound(PetNotFound);

        // Kaydı bir veteriner giriyorsa "uygulayan veteriner" her zaman kendisidir.
        if (scope.Data.VeterinarianId is { } myVetId)
            record.VeterinarianId = myVetId;

        var check = await ValidateAsync(record);
        if (!check.Succeeded)
            return ServiceResult<VaccineRecord>.From(check);

        var entity = new VaccineRecord
        {
            PetId = record.PetId,
            VaccineName = record.VaccineName.Trim(),
            AppliedDate = record.AppliedDate,
            NextDueDate = record.NextDueDate,
            VeterinarianId = record.VeterinarianId,
            Notes = string.IsNullOrWhiteSpace(record.Notes) ? null : record.Notes.Trim()
        };

        _context.VaccineRecords.Add(entity);
        await _context.SaveChangesAsync();
        return ServiceResult<VaccineRecord>.Success(entity);
    }

    public async Task<ServiceResult> UpdateAsync(VaccineRecord record)
    {
        var scope = await ManageScopeAsync();
        if (!scope.Succeeded)
            return scope;

        var entity = await scope.Data!.EditableRecords.FirstOrDefaultAsync(r => r.Id == record.Id);
        if (entity is null)
            return ServiceResult.NotFound(RecordNotFound);

        // Kayıt başka bir hayvana taşınamaz; PetId her zaman mevcut kayıttan alınır.
        record.PetId = entity.PetId;

        // Veteriner kaydı başka hekime devredemez; Admin seçimi serbesttir.
        if (scope.Data.VeterinarianId is { } myVetId)
            record.VeterinarianId = myVetId;

        var check = await ValidateAsync(record);
        if (!check.Succeeded)
            return check;

        entity.VaccineName = record.VaccineName.Trim();
        entity.AppliedDate = record.AppliedDate;
        entity.NextDueDate = record.NextDueDate;
        entity.VeterinarianId = record.VeterinarianId;
        entity.Notes = string.IsNullOrWhiteSpace(record.Notes) ? null : record.Notes.Trim();

        await _context.SaveChangesAsync();
        return ServiceResult.Success();
    }

    public async Task<ServiceResult> DeleteAsync(int id)
    {
        var scope = await ManageScopeAsync();
        if (!scope.Succeeded)
            return scope;

        var entity = await scope.Data!.EditableRecords.FirstOrDefaultAsync(r => r.Id == id);
        if (entity is null)
            return ServiceResult.NotFound(RecordNotFound);

        _context.VaccineRecords.Remove(entity);
        await _context.SaveChangesAsync();
        return ServiceResult.Success();
    }

    public async Task<ServiceResult<List<VaccineScheduleItemDto>>> GetScheduleAsync(int? petId = null, int daysAhead = 30)
    {
        List<int> petIds;
        if (petId is not null)
        {
            if (!await _petService.CanViewAsync(petId.Value))
                return ServiceResult<List<VaccineScheduleItemDto>>.NotFound(PetNotFound);
            petIds = [petId.Value];
        }
        else
        {
            petIds = await _petService.GetAccessiblePetIdsAsync();
        }

        return ServiceResult<List<VaccineScheduleItemDto>>.Success(await BuildScheduleAsync(petIds, daysAhead));
    }

    public async Task<ServiceResult<List<VaccineScheduleItemDto>>> GetMyScheduleAsync(int? petId = null, int daysAhead = 30)
    {
        var myPetIds = await _petService.GetMyPetIdsAsync();

        if (petId is not null)
        {
            if (!myPetIds.Contains(petId.Value))
                return ServiceResult<List<VaccineScheduleItemDto>>.NotFound(PetNotFound);
            myPetIds = [petId.Value];
        }

        return ServiceResult<List<VaccineScheduleItemDto>>.Success(await BuildScheduleAsync(myPetIds, daysAhead));
    }

    public async Task<ServiceResult<List<PetVaccineHistoryDto>>> GetMyVaccineHistoryAsync(int? petId = null, int daysAhead = 365)
    {
        var myPetIds = await _petService.GetMyPetIdsAsync();

        if (petId is not null)
        {
            if (!myPetIds.Contains(petId.Value))
                return ServiceResult<List<PetVaccineHistoryDto>>.NotFound(PetNotFound);
            myPetIds = [petId.Value];
        }

        if (myPetIds.Count == 0)
            return ServiceResult<List<PetVaccineHistoryDto>>.Success([]);

        var pets = await _context.Pets
            .AsNoTracking()
            .Where(p => myPetIds.Contains(p.Id))
            .OrderBy(p => p.Name)
            .Select(p => new
            {
                p.Id,
                p.Name,
                p.Species,
                History = p.VaccineRecords
                    .OrderByDescending(r => r.AppliedDate)
                    .ThenByDescending(r => r.Id)
                    .Select(r => new VaccineRecordDto(
                        r.Id,
                        r.VaccineName,
                        r.AppliedDate,
                        r.NextDueDate,
                        r.Veterinarian != null ? r.Veterinarian.FullName : null,
                        r.Notes))
                    .ToList()
            })
            .ToListAsync();

        // Yaklaşan dozlar takvimle aynı kuralla (her aşının en son uygulaması esas alınarak) hesaplanır.
        var upcoming = await BuildScheduleAsync(myPetIds, daysAhead);

        var result = pets
            .Select(p => new PetVaccineHistoryDto(
                p.Id,
                p.Name,
                p.Species,
                p.History,
                upcoming.Where(u => u.PetId == p.Id).ToList()))
            .ToList();

        return ServiceResult<List<PetVaccineHistoryDto>>.Success(result);
    }

    /// <summary>Verilen (yetki kontrolü yapılmış) hayvanların yaklaşan ve gecikmiş aşıları.</summary>
    private async Task<List<VaccineScheduleItemDto>> BuildScheduleAsync(List<int> petIds, int daysAhead)
    {
        if (petIds.Count == 0)
            return [];

        daysAhead = Math.Clamp(daysAhead, 1, MaxDaysAhead);
        var today = DateOnly.FromDateTime(DateTime.Today);
        var limit = today.AddDays(daysAhead);

        var records = await _context.VaccineRecords
            .AsNoTracking()
            .Where(r => petIds.Contains(r.PetId))
            .Select(r => new
            {
                r.PetId,
                PetName = r.Pet!.Name,
                r.Pet.Species,
                r.VaccineName,
                r.AppliedDate,
                r.NextDueDate
            })
            .ToListAsync();

        // Aynı aşı tekrar yapıldıysa eski kaydın "sonraki doz" tarihi artık geçerli değildir;
        // bu yüzden her (hayvan, aşı adı) çifti için en son uygulama esas alınır.
        var schedule = records
            .GroupBy(r => new { r.PetId, Name = r.VaccineName.Trim().ToLowerInvariant() })
            .Select(g => g.OrderByDescending(r => r.AppliedDate).First())
            .Where(r => r.NextDueDate is not null && r.NextDueDate.Value <= limit)
            .Select(r => new VaccineScheduleItemDto(
                r.PetId,
                r.PetName,
                r.Species,
                r.VaccineName,
                r.AppliedDate,
                r.NextDueDate!.Value,
                r.NextDueDate.Value.DayNumber - today.DayNumber))
            .OrderBy(i => i.NextDueDate)
            .ThenBy(i => i.PetName)
            .ToList();

        return schedule;
    }

    private async Task<ServiceResult> ValidateAsync(VaccineRecord record)
    {
        var validation = EntityValidator.Validate(record);
        if (!validation.Succeeded)
            return validation;

        if (record.VeterinarianId is not null &&
            !await _context.Veterinarians.AnyAsync(v => v.Id == record.VeterinarianId))
        {
            return ServiceResult.Invalid("Seçilen veteriner bulunamadı.");
        }

        return ServiceResult.Success();
    }

    // ================================================================ Yönetim kapsamı

    public async Task<ServiceResult<List<Pet>>> GetManageablePetsAsync()
    {
        var scope = await ManageScopeAsync();
        if (!scope.Succeeded)
            return ServiceResult<List<Pet>>.From(scope);

        var pets = await scope.Data!.Pets
            .AsNoTracking()
            .Include(p => p.Owner)
            .OrderBy(p => p.Name)
            .ToListAsync();

        return ServiceResult<List<Pet>>.Success(pets);
    }

    public async Task<ServiceResult<List<VaccineRecord>>> GetManageableRecordsAsync(int? petId = null)
    {
        var scope = await ManageScopeAsync();
        if (!scope.Succeeded)
            return ServiceResult<List<VaccineRecord>>.From(scope);

        var query = scope.Data!.Records;
        if (petId is not null)
            query = query.Where(r => r.PetId == petId);

        var records = await query
            .AsNoTracking()
            .Include(r => r.Pet!).ThenInclude(p => p.Owner)
            .Include(r => r.Veterinarian)
            .OrderByDescending(r => r.AppliedDate)
            .ThenBy(r => r.Pet!.Name)
            .ToListAsync();

        return ServiceResult<List<VaccineRecord>>.Success(records);
    }

    public async Task<ServiceResult<VaccineRecord>> GetEditableByIdAsync(int id)
    {
        var scope = await ManageScopeAsync();
        if (!scope.Succeeded)
            return ServiceResult<VaccineRecord>.From(scope);

        var record = await scope.Data!.EditableRecords
            .AsNoTracking()
            .Include(r => r.Pet!).ThenInclude(p => p.Owner)
            .Include(r => r.Veterinarian)
            .FirstOrDefaultAsync(r => r.Id == id);

        return record is null
            ? ServiceResult<VaccineRecord>.NotFound(RecordNotFound)
            : ServiceResult<VaccineRecord>.Success(record);
    }

    /// <summary>Yazma işlemlerinin kapsamı: erişilebilen hastalar, görülebilen ve değiştirilebilen kayıtlar.</summary>
    private sealed record ManageScope(
        IQueryable<Pet> Pets,
        IQueryable<VaccineRecord> Records,
        IQueryable<VaccineRecord> EditableRecords,
        int? VeterinarianId);

    /// <summary>
    /// Admin: her şey. Veteriner: kendi kliniğinde (o klinikteki herhangi bir hekimden) randevusu olan hastalar;
    /// kayıtları görür, ancak yalnızca kendi uyguladığı kayıtları düzenleyip silebilir. Diğer roller: Forbidden.
    /// </summary>
    private async Task<ServiceResult<ManageScope>> ManageScopeAsync()
    {
        if (_currentUser.IsAdmin)
        {
            return ServiceResult<ManageScope>.Success(
                new ManageScope(_context.Pets, _context.VaccineRecords, _context.VaccineRecords, null));
        }

        if (!_currentUser.IsVeterinarian)
            return ServiceResult<ManageScope>.Forbidden(StaffOnly);

        var vet = await _veterinarianService.GetCurrentVeterinarianAsync();
        if (vet is null)
            return ServiceResult<ManageScope>.Forbidden(NotLinkedToVeterinarian);

        var vetId = vet.Id;
        var clinicId = vet.ClinicId;

        var pets = _context.Pets.Where(p => p.Appointments.Any(a => a.Veterinarian!.ClinicId == clinicId));
        var records = _context.VaccineRecords.Where(r =>
            r.Pet!.Appointments.Any(a => a.Veterinarian!.ClinicId == clinicId));
        var editable = records.Where(r => r.VeterinarianId == vetId);

        return ServiceResult<ManageScope>.Success(new ManageScope(pets, records, editable, vetId));
    }
}
