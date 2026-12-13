using VeterinerKlinikSistemi.DTOs;
using VeterinerKlinikSistemi.Models.Entities;

namespace VeterinerKlinikSistemi.Services;

/// <summary>
/// Aşı kayıtları ve aşı takvimi. Erişim, hayvana erişim kuralıyla aynıdır
/// (Admin, hayvanın sahibi veya hayvanı tedavi eden veteriner); kapsam IPetService'ten gelir.
/// </summary>
public interface IVaccineService
{
    Task<ServiceResult<List<VaccineRecord>>> GetByPetAsync(int petId);
    Task<ServiceResult<VaccineRecord>> GetByIdAsync(int id);
    Task<ServiceResult<VaccineRecord>> AddAsync(VaccineRecord record);
    Task<ServiceResult> UpdateAsync(VaccineRecord record);
    Task<ServiceResult> DeleteAsync(int id);

    /// <summary>
    /// Yaklaşan ve gecikmiş aşılar. Her (hayvan, aşı) için yalnızca en son uygulamanın
    /// "sonraki doz" tarihi dikkate alınır. petId verilmezse erişilebilen tüm hayvanlar.
    /// </summary>
    Task<ServiceResult<List<VaccineScheduleItemDto>>> GetScheduleAsync(int? petId = null, int daysAhead = 30);

    /// <summary>
    /// Üye paneli: yalnızca giriş yapan kullanıcının KENDİ hayvanlarının aşı takvimi (rolden bağımsız).
    /// Başkasının hayvanının Id'si verilirse NotFound döner.
    /// </summary>
    Task<ServiceResult<List<VaccineScheduleItemDto>>> GetMyScheduleAsync(int? petId = null, int daysAhead = 30);
}
