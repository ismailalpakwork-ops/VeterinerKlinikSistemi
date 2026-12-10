using VeterinerKlinikSistemi.Models.Entities;

namespace VeterinerKlinikSistemi.Services;

/// <summary>Klinik hizmetleri (muayene, aşı vb.). Okuma herkese açık; yazma yalnızca Admin.</summary>
public interface IServiceItemService
{
    Task<List<ServiceItem>> GetAllAsync(int? clinicId = null, bool onlyActive = false);
    Task<ServiceItem?> GetByIdAsync(int id);
    Task<ServiceResult<ServiceItem>> CreateAsync(ServiceItem item);
    Task<ServiceResult> UpdateAsync(ServiceItem item);
    Task<ServiceResult> DeleteAsync(int id);
}
