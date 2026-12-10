using VeterinerKlinikSistemi.Models.Entities;

namespace VeterinerKlinikSistemi.Services;

/// <summary>Klinik yönetimi. Okuma herkese açık; ekleme/güncelleme/silme yalnızca Admin.</summary>
public interface IClinicService
{
    Task<List<Clinic>> GetAllAsync(bool onlyActive = false);
    Task<Clinic?> GetByIdAsync(int id);
    Task<ServiceResult<Clinic>> CreateAsync(Clinic clinic);
    Task<ServiceResult> UpdateAsync(Clinic clinic);
    Task<ServiceResult> DeleteAsync(int id);
}
