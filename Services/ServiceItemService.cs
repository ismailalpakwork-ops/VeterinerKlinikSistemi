using Microsoft.EntityFrameworkCore;
using VeterinerKlinikSistemi.Data;
using VeterinerKlinikSistemi.Models.Entities;

namespace VeterinerKlinikSistemi.Services;

public class ServiceItemService : IServiceItemService
{
    private readonly ApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;

    public ServiceItemService(ApplicationDbContext context, ICurrentUserService currentUser)
    {
        _context = context;
        _currentUser = currentUser;
    }

    public Task<List<ServiceItem>> GetAllAsync(int? clinicId = null, bool onlyActive = false) =>
        _context.ServiceItems
            .AsNoTracking()
            .Include(s => s.Clinic)
            .Where(s => clinicId == null || s.ClinicId == clinicId)
            .Where(s => !onlyActive || (s.IsActive && s.Clinic!.IsActive))
            .OrderBy(s => s.Clinic!.Name).ThenBy(s => s.Name)
            .ToListAsync();

    public Task<ServiceItem?> GetByIdAsync(int id) =>
        _context.ServiceItems
            .AsNoTracking()
            .Include(s => s.Clinic)
            .Include(s => s.Veterinarians.OrderBy(v => v.FullName))
            .FirstOrDefaultAsync(s => s.Id == id);

    public async Task<ServiceResult<ServiceItem>> CreateAsync(ServiceItem item)
    {
        if (!_currentUser.IsAdmin)
            return ServiceResult<ServiceItem>.Forbidden();

        var check = await ValidateAsync(item);
        if (!check.Succeeded)
            return ServiceResult<ServiceItem>.From(check);

        var entity = new ServiceItem
        {
            Name = item.Name.Trim(),
            Description = item.Description?.Trim(),
            DurationMinutes = item.DurationMinutes,
            Price = item.Price,
            IsActive = item.IsActive,
            ClinicId = item.ClinicId
        };

        _context.ServiceItems.Add(entity);
        await _context.SaveChangesAsync();
        return ServiceResult<ServiceItem>.Success(entity);
    }

    public async Task<ServiceResult> UpdateAsync(ServiceItem item)
    {
        if (!_currentUser.IsAdmin)
            return ServiceResult.Forbidden();

        var entity = await _context.ServiceItems
            .Include(s => s.Veterinarians)
            .FirstOrDefaultAsync(s => s.Id == item.Id);
        if (entity is null)
            return ServiceResult.NotFound("Hizmet bulunamadı.");

        var check = await ValidateAsync(item);
        if (!check.Succeeded)
            return check;

        // Not: Süre değişikliği mevcut randevuların bitiş saatini değiştirmez;
        // yalnızca bundan sonra alınacak randevular yeni süreyle hesaplanır.
        entity.Name = item.Name.Trim();
        entity.Description = item.Description?.Trim();
        entity.DurationMinutes = item.DurationMinutes;
        entity.Price = item.Price;
        entity.IsActive = item.IsActive;
        entity.ClinicId = item.ClinicId;

        // Hizmet başka bir kliniğe taşındıysa eski kliniğin veterinerleriyle eşleştirmesi kaldırılır.
        foreach (var vet in entity.Veterinarians.Where(v => v.ClinicId != entity.ClinicId).ToList())
            entity.Veterinarians.Remove(vet);

        await _context.SaveChangesAsync();
        return ServiceResult.Success();
    }

    public async Task<ServiceResult> DeleteAsync(int id)
    {
        if (!_currentUser.IsAdmin)
            return ServiceResult.Forbidden();

        var entity = await _context.ServiceItems.FindAsync(id);
        if (entity is null)
            return ServiceResult.NotFound("Hizmet bulunamadı.");

        if (await _context.Appointments.AnyAsync(a => a.ServiceItemId == id))
            return ServiceResult.Conflict(
                "Bu hizmete ait randevu kayıtları var. Geçmişi korumak için silmek yerine hizmeti pasif yapabilirsiniz.");

        _context.ServiceItems.Remove(entity);
        await _context.SaveChangesAsync();
        return ServiceResult.Success();
    }

    private async Task<ServiceResult> ValidateAsync(ServiceItem item)
    {
        var validation = EntityValidator.Validate(item);
        if (!validation.Succeeded)
            return validation;

        if (!await _context.Clinics.AnyAsync(c => c.Id == item.ClinicId))
            return ServiceResult.Invalid("Seçilen klinik bulunamadı.");

        var name = item.Name.Trim();
        if (await _context.ServiceItems.AnyAsync(s => s.ClinicId == item.ClinicId && s.Name == name && s.Id != item.Id))
            return ServiceResult.Conflict($"Bu klinikte '{name}' adında bir hizmet zaten var.");

        return ServiceResult.Success();
    }
}
