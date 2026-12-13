using Microsoft.EntityFrameworkCore;
using VeterinerKlinikSistemi.Data;
using VeterinerKlinikSistemi.Models.Entities;

namespace VeterinerKlinikSistemi.Services;

public class PetService : IPetService
{
    private const string PetNotFound = "Hayvan bulunamadı.";

    private readonly ApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;
    private readonly IVeterinarianService _veterinarianService;

    public PetService(
        ApplicationDbContext context,
        ICurrentUserService currentUser,
        IVeterinarianService veterinarianService)
    {
        _context = context;
        _currentUser = currentUser;
        _veterinarianService = veterinarianService;
    }

    /// <summary>
    /// Tüm okuma sorgularının başladığı nokta: kullanıcının görmeye yetkili olduğu hayvanlar.
    /// Id ile yapılan her arama bu sorgu üzerinden yapıldığı için URL'deki Id değiştirilse bile
    /// başkasının hayvanı dönmez.
    /// </summary>
    private async Task<IQueryable<Pet>> ViewablePetsAsync()
    {
        var pets = _context.Pets.AsQueryable();

        if (_currentUser.IsAdmin)
            return pets;

        var userId = _currentUser.UserId;
        if (userId is null)
            return pets.Where(_ => false);

        var vetId = await _veterinarianService.GetCurrentVeterinarianIdAsync();

        return pets.Where(p =>
            p.OwnerId == userId ||
            (vetId != null && p.Appointments.Any(a => a.VeterinarianId == vetId)));
    }

    /// <summary>Düzenleme/silme kapsamı: yalnızca Admin veya hayvanın sahibi.</summary>
    private IQueryable<Pet> EditablePets()
    {
        if (_currentUser.IsAdmin)
            return _context.Pets;

        var userId = _currentUser.UserId;
        return userId is null
            ? _context.Pets.Where(_ => false)
            : _context.Pets.Where(p => p.OwnerId == userId);
    }

    /// <summary>Üye paneli kapsamı: rolden bağımsız olarak yalnızca kullanıcının kendi hayvanları.</summary>
    private IQueryable<Pet> MyPets()
    {
        var userId = _currentUser.UserId;
        return userId is null
            ? _context.Pets.Where(_ => false)
            : _context.Pets.Where(p => p.OwnerId == userId);
    }

    public async Task<List<Pet>> GetAccessiblePetsAsync()
    {
        var query = await ViewablePetsAsync();
        return await query
            .AsNoTracking()
            .Include(p => p.Owner)
            .OrderBy(p => p.Name)
            .ToListAsync();
    }

    public async Task<ServiceResult<Pet>> GetByIdAsync(int id)
    {
        var query = await ViewablePetsAsync();
        var pet = await query
            .AsNoTracking()
            .Include(p => p.Owner)
            .Include(p => p.VaccineRecords.OrderByDescending(v => v.AppliedDate))
                .ThenInclude(v => v.Veterinarian)
            .FirstOrDefaultAsync(p => p.Id == id);

        return pet is null
            ? ServiceResult<Pet>.NotFound(PetNotFound)
            : ServiceResult<Pet>.Success(pet);
    }

    public async Task<bool> CanViewAsync(int petId)
    {
        var query = await ViewablePetsAsync();
        return await query.AnyAsync(p => p.Id == petId);
    }

    public async Task<List<int>> GetAccessiblePetIdsAsync()
    {
        var query = await ViewablePetsAsync();
        return await query.Select(p => p.Id).ToListAsync();
    }

    public async Task<ServiceResult<Pet>> CreateAsync(Pet pet)
    {
        var userId = _currentUser.UserId;
        if (userId is null || !(_currentUser.IsAdmin || _currentUser.IsMember))
            return ServiceResult<Pet>.Forbidden("Hayvan kaydını yalnızca üyeler veya yönetici ekleyebilir.");

        var validation = EntityValidator.Validate(pet);
        if (!validation.Succeeded)
            return ServiceResult<Pet>.From(validation);

        // Sahip bilgisi formdan/istekten güvenilmez: üye için her zaman giriş yapan kullanıcıdır.
        // Yalnızca Admin başka bir kullanıcı adına kayıt açabilir.
        var ownerId = userId;
        if (_currentUser.IsAdmin && !string.IsNullOrWhiteSpace(pet.OwnerId) && pet.OwnerId != userId)
        {
            if (!await _context.Users.AnyAsync(u => u.Id == pet.OwnerId))
                return ServiceResult<Pet>.Invalid("Seçilen sahip (kullanıcı) bulunamadı.");
            ownerId = pet.OwnerId;
        }

        return await AddPetAsync(pet, ownerId);
    }

    public Task<ServiceResult> UpdateAsync(Pet pet) => UpdateInScopeAsync(EditablePets(), pet);

    /// <summary>Güncellenecek kayıt yalnızca verilen kapsam içinde aranır (kapsam dışı → NotFound).</summary>
    private async Task<ServiceResult> UpdateInScopeAsync(IQueryable<Pet> scope, Pet pet)
    {
        var entity = await scope.FirstOrDefaultAsync(p => p.Id == pet.Id);
        if (entity is null)
            return ServiceResult.NotFound(PetNotFound);

        var validation = EntityValidator.Validate(pet);
        if (!validation.Succeeded)
            return validation;

        // OwnerId bilinçli olarak güncellenmez: hayvan başka bir kullanıcıya aktarılamaz.
        entity.Name = pet.Name.Trim();
        entity.Species = pet.Species.Trim();
        entity.Breed = pet.Breed?.Trim();
        entity.Gender = pet.Gender;
        entity.BirthDate = pet.BirthDate;
        entity.WeightKg = pet.WeightKg;
        entity.Notes = pet.Notes?.Trim();

        await _context.SaveChangesAsync();
        return ServiceResult.Success();
    }

    public async Task<ServiceResult> DeleteAsync(int id)
    {
        var entity = await EditablePets().FirstOrDefaultAsync(p => p.Id == id);
        if (entity is null)
            return ServiceResult.NotFound(PetNotFound);

        var now = DateTime.Now;
        var hasActiveAppointment = await _context.Appointments.AnyAsync(a =>
            a.PetId == id &&
            a.StartTime > now &&
            (a.Status == AppointmentStatus.Beklemede || a.Status == AppointmentStatus.Onaylandi));

        if (hasActiveAppointment)
            return ServiceResult.Conflict("Bu hayvanın ileri tarihli aktif randevusu var. Önce randevuyu iptal ediniz.");

        _context.Pets.Remove(entity); // Aşı ve randevu kayıtları cascade ile silinir.
        await _context.SaveChangesAsync();
        return ServiceResult.Success();
    }

    // ================================================================ Üye paneli

    public Task<List<Pet>> GetMyPetsAsync() =>
        MyPets()
            .AsNoTracking()
            .OrderBy(p => p.Name)
            .ToListAsync();

    public async Task<ServiceResult<Pet>> GetMyPetByIdAsync(int id)
    {
        var pet = await MyPets()
            .AsNoTracking()
            .Include(p => p.VaccineRecords.OrderByDescending(v => v.AppliedDate))
                .ThenInclude(v => v.Veterinarian)
            .FirstOrDefaultAsync(p => p.Id == id);

        return pet is null
            ? ServiceResult<Pet>.NotFound(PetNotFound)
            : ServiceResult<Pet>.Success(pet);
    }

    public Task<List<int>> GetMyPetIdsAsync() => MyPets().Select(p => p.Id).ToListAsync();

    public async Task<ServiceResult<Pet>> CreateMyPetAsync(Pet pet)
    {
        var userId = _currentUser.UserId;
        if (userId is null)
            return ServiceResult<Pet>.Forbidden("Hayvan eklemek için giriş yapmalısınız.");

        var validation = EntityValidator.Validate(pet);
        if (!validation.Succeeded)
            return ServiceResult<Pet>.From(validation);

        return await AddPetAsync(pet, userId);
    }

    public Task<ServiceResult> UpdateMyPetAsync(Pet pet) => UpdateInScopeAsync(MyPets(), pet);

    // ================================================================ Yardımcı

    /// <summary>Yeni kayıt yalnızca izin verilen alanlardan oluşturulur (mass assignment engeli).</summary>
    private async Task<ServiceResult<Pet>> AddPetAsync(Pet pet, string ownerId)
    {
        var entity = new Pet
        {
            Name = pet.Name.Trim(),
            Species = pet.Species.Trim(),
            Breed = string.IsNullOrWhiteSpace(pet.Breed) ? null : pet.Breed.Trim(),
            Gender = pet.Gender,
            BirthDate = pet.BirthDate,
            WeightKg = pet.WeightKg,
            Notes = string.IsNullOrWhiteSpace(pet.Notes) ? null : pet.Notes.Trim(),
            OwnerId = ownerId
        };

        _context.Pets.Add(entity);
        await _context.SaveChangesAsync();
        return ServiceResult<Pet>.Success(entity);
    }
}
