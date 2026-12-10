using VeterinerKlinikSistemi.Models.Entities;

namespace VeterinerKlinikSistemi.Services;

/// <summary>
/// Veteriner yönetimi ve çalışma saatleri (müsaitlik) kontrolü.
/// Veteriner ekleme/silme yalnızca Admin; çalışma saatlerini Admin veya veterinerin kendisi düzenler.
/// </summary>
public interface IVeterinarianService
{
    Task<List<Veterinarian>> GetAllAsync(int? clinicId = null, bool onlyActive = false);
    Task<Veterinarian?> GetByIdAsync(int id);

    /// <summary>Giriş yapan kullanıcı bir veteriner hesabına bağlıysa o veterinerin Id'si.</summary>
    Task<int?> GetCurrentVeterinarianIdAsync();

    Task<ServiceResult<Veterinarian>> CreateAsync(Veterinarian veterinarian);
    Task<ServiceResult> UpdateAsync(Veterinarian veterinarian);
    Task<ServiceResult> DeleteAsync(int id);

    Task<List<VetAvailability>> GetAvailabilitiesAsync(int veterinarianId);
    Task<ServiceResult<VetAvailability>> AddAvailabilityAsync(VetAvailability availability);
    Task<ServiceResult> RemoveAvailabilityAsync(int availabilityId);

    /// <summary>
    /// Veterinerin verilen gündeki çalışma aralıkları; kliniğin açılış/kapanış saatleriyle
    /// kesiştirilmiş halde döner. Veteriner veya klinik pasifse boş liste döner.
    /// </summary>
    Task<List<TimeWindow>> GetWorkingWindowsAsync(int veterinarianId, DateOnly date);

    /// <summary>[start, end) aralığı veterinerin tek bir çalışma aralığının tamamen içinde mi?</summary>
    Task<bool> IsWithinWorkingHoursAsync(int veterinarianId, DateTime start, DateTime end);
}
