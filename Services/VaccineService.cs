using Microsoft.EntityFrameworkCore;
using VeterinerKlinikSistemi.Data;
using VeterinerKlinikSistemi.DTOs;
using VeterinerKlinikSistemi.Models.Entities;

namespace VeterinerKlinikSistemi.Services;

public class VaccineService : IVaccineService
{
    private const string PetNotFound = "Hayvan bulunamadı.";
    private const string RecordNotFound = "Aşı kaydı bulunamadı.";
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
        if (!await _petService.CanViewAsync(record.PetId))
            return ServiceResult<VaccineRecord>.NotFound(PetNotFound);

        var check = await ValidateAsync(record);
        if (!check.Succeeded)
            return ServiceResult<VaccineRecord>.From(check);

        var entity = new VaccineRecord
        {
            PetId = record.PetId,
            VaccineName = record.VaccineName.Trim(),
            AppliedDate = record.AppliedDate,
            NextDueDate = record.NextDueDate,
            VeterinarianId = await ResolveVeterinarianIdAsync(record.VeterinarianId),
            Notes = record.Notes?.Trim()
        };

        _context.VaccineRecords.Add(entity);
        await _context.SaveChangesAsync();
        return ServiceResult<VaccineRecord>.Success(entity);
    }

    public async Task<ServiceResult> UpdateAsync(VaccineRecord record)
    {
        var entity = await _context.VaccineRecords.FindAsync(record.Id);
        if (entity is null || !await _petService.CanViewAsync(entity.PetId))
            return ServiceResult.NotFound(RecordNotFound);

        // Kayıt başka bir hayvana taşınamaz; PetId her zaman mevcut kayıttan alınır.
        record.PetId = entity.PetId;

        var check = await ValidateAsync(record);
        if (!check.Succeeded)
            return check;

        entity.VaccineName = record.VaccineName.Trim();
        entity.AppliedDate = record.AppliedDate;
        entity.NextDueDate = record.NextDueDate;
        entity.VeterinarianId = await ResolveVeterinarianIdAsync(record.VeterinarianId);
        entity.Notes = record.Notes?.Trim();

        await _context.SaveChangesAsync();
        return ServiceResult.Success();
    }

    public async Task<ServiceResult> DeleteAsync(int id)
    {
        var entity = await _context.VaccineRecords.FindAsync(id);
        if (entity is null || !await _petService.CanViewAsync(entity.PetId))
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

    /// <summary>
    /// Kaydı bir veteriner giriyorsa "uygulayan veteriner" her zaman kendisidir;
    /// başka veteriner adına kayıt açamaz. Diğer roller seçimi serbest bırakır.
    /// </summary>
    private async Task<int?> ResolveVeterinarianIdAsync(int? requested)
    {
        if (_currentUser.IsAdmin)
            return requested;

        var myVetId = await _veterinarianService.GetCurrentVeterinarianIdAsync();
        return myVetId ?? requested;
    }
}
