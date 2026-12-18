using VeterinerKlinikSistemi.DTOs;
using VeterinerKlinikSistemi.Models.Entities;

namespace VeterinerKlinikSistemi.Services;

/// <summary>
/// Aşı kayıtları ve aşı takvimi.
/// Okuma: hayvana erişim kuralıyla aynıdır (Admin, hayvanın sahibi veya hayvanı tedavi eden veteriner).
/// Yazma (ekleme/düzenleme/silme) yalnızca sağlık personelindedir; üyeler aşı kayıtlarını salt okunur görür:
///  - Admin: tüm hayvanlar ve tüm kayıtlar.
///  - Veteriner: kendi kliniğinde randevusu olan hastalar; düzenleme/silme yalnızca kendi uyguladığı kayıtlarda.
/// Kapsam dışı Id istendiğinde kayıt hiç yokmuş gibi NotFound döner (IDOR).
/// </summary>
public interface IVaccineService
{
    Task<ServiceResult<List<VaccineRecord>>> GetByPetAsync(int petId);
    Task<ServiceResult<VaccineRecord>> GetByIdAsync(int id);
    Task<ServiceResult<VaccineRecord>> AddAsync(VaccineRecord record);
    Task<ServiceResult> UpdateAsync(VaccineRecord record);
    Task<ServiceResult> DeleteAsync(int id);

    // ---------------------------------------------------------------- Yönetim (Admin / Veteriner paneli)

    /// <summary>Aşı kaydı eklenebilecek hastalar (sahibiyle birlikte). Üye için Forbidden.</summary>
    Task<ServiceResult<List<Pet>>> GetManageablePetsAsync();

    /// <summary>Yönetim kapsamındaki hastaların aşı kayıtları (yeniden eskiye). petId ile daraltılabilir.</summary>
    Task<ServiceResult<List<VaccineRecord>>> GetManageableRecordsAsync(int? petId = null);

    /// <summary>Düzenlenebilir/silinebilir tek kayıt (veteriner için yalnızca kendi uyguladığı). Değilse NotFound.</summary>
    Task<ServiceResult<VaccineRecord>> GetEditableByIdAsync(int id);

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

    /// <summary>
    /// Giriş yapan kullanıcının KENDİ hayvanlarının aşı geçmişi (tüm kayıtlar, yeniden eskiye) ve
    /// <paramref name="daysAhead"/> gün içindeki yaklaşan/gecikmiş dozları. petId verilmezse tüm hayvanları döner;
    /// başkasının hayvanının Id'si verilirse NotFound döner. REST API ve MCP aynı metodu kullanır.
    /// </summary>
    Task<ServiceResult<List<PetVaccineHistoryDto>>> GetMyVaccineHistoryAsync(int? petId = null, int daysAhead = 365);
}
