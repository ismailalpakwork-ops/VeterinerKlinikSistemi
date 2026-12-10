using Microsoft.EntityFrameworkCore;
using VeterinerKlinikSistemi.Data;
using VeterinerKlinikSistemi.Models.Entities;

namespace VeterinerKlinikSistemi.Services;

public class ClinicService : IClinicService
{
    private readonly ApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;

    public ClinicService(ApplicationDbContext context, ICurrentUserService currentUser)
    {
        _context = context;
        _currentUser = currentUser;
    }

    public Task<List<Clinic>> GetAllAsync(bool onlyActive = false) =>
        _context.Clinics
            .AsNoTracking()
            .Where(c => !onlyActive || c.IsActive)
            .OrderBy(c => c.Name)
            .ToListAsync();

    public Task<Clinic?> GetByIdAsync(int id) =>
        _context.Clinics
            .AsNoTracking()
            .Include(c => c.Veterinarians.OrderBy(v => v.FullName))
            .Include(c => c.ServiceItems.OrderBy(s => s.Name))
            .FirstOrDefaultAsync(c => c.Id == id);

    public async Task<ServiceResult<Clinic>> CreateAsync(Clinic clinic)
    {
        if (!_currentUser.IsAdmin)
            return ServiceResult<Clinic>.Forbidden();

        var validation = EntityValidator.Validate(clinic);
        if (!validation.Succeeded)
            return ServiceResult<Clinic>.From(validation);

        var name = clinic.Name.Trim();
        if (await _context.Clinics.AnyAsync(c => c.Name == name))
            return ServiceResult<Clinic>.Conflict($"'{name}' adında bir klinik zaten var.");

        // Yalnızca izin verilen alanlar kopyalanır (overposting koruması).
        var entity = new Clinic
        {
            Name = name,
            Address = clinic.Address.Trim(),
            Phone = clinic.Phone.Trim(),
            Email = clinic.Email?.Trim(),
            OpeningTime = clinic.OpeningTime,
            ClosingTime = clinic.ClosingTime,
            IsActive = clinic.IsActive
        };

        _context.Clinics.Add(entity);
        await _context.SaveChangesAsync();
        return ServiceResult<Clinic>.Success(entity);
    }

    public async Task<ServiceResult> UpdateAsync(Clinic clinic)
    {
        if (!_currentUser.IsAdmin)
            return ServiceResult.Forbidden();

        var validation = EntityValidator.Validate(clinic);
        if (!validation.Succeeded)
            return validation;

        var entity = await _context.Clinics.FindAsync(clinic.Id);
        if (entity is null)
            return ServiceResult.NotFound("Klinik bulunamadı.");

        var name = clinic.Name.Trim();
        if (await _context.Clinics.AnyAsync(c => c.Name == name && c.Id != clinic.Id))
            return ServiceResult.Conflict($"'{name}' adında başka bir klinik zaten var.");

        entity.Name = name;
        entity.Address = clinic.Address.Trim();
        entity.Phone = clinic.Phone.Trim();
        entity.Email = clinic.Email?.Trim();
        entity.OpeningTime = clinic.OpeningTime;
        entity.ClosingTime = clinic.ClosingTime;
        entity.IsActive = clinic.IsActive;

        await _context.SaveChangesAsync();
        return ServiceResult.Success();
    }

    public async Task<ServiceResult> DeleteAsync(int id)
    {
        if (!_currentUser.IsAdmin)
            return ServiceResult.Forbidden();

        var entity = await _context.Clinics.FindAsync(id);
        if (entity is null)
            return ServiceResult.NotFound("Klinik bulunamadı.");

        // Veteriner/hizmet ilişkileri Restrict olduğu için önce kullanıcıya anlaşılır mesaj verilir.
        if (await _context.Veterinarians.AnyAsync(v => v.ClinicId == id) ||
            await _context.ServiceItems.AnyAsync(s => s.ClinicId == id))
        {
            return ServiceResult.Conflict(
                "Bu kliniğe bağlı veteriner veya hizmet kaydı var. Silmek yerine kliniği pasif yapabilirsiniz.");
        }

        _context.Clinics.Remove(entity);
        await _context.SaveChangesAsync();
        return ServiceResult.Success();
    }
}
