using VeterinerKlinikSistemi.DTOs;
using VeterinerKlinikSistemi.Models.Entities;

namespace VeterinerKlinikSistemi.Services;

/// <summary>
/// Veteriner yönetimi, verebildiği hizmetler, giriş hesabı eşleştirmesi ve çalışma saatleri (müsaitlik).
/// Veteriner ekleme/silme yalnızca Admin; çalışma saatlerini Admin veya veterinerin kendisi düzenler.
/// </summary>
public interface IVeterinarianService
{
    /// <summary>Veterinerler; klinik ve verebildiği hizmete göre isteğe bağlı filtrelenir.</summary>
    Task<List<Veterinarian>> GetAllAsync(int? clinicId = null, bool onlyActive = false, int? serviceItemId = null);

    /// <summary>Klinik, çalışma saatleri, verebildiği hizmetler ve bağlı hesap ile birlikte.</summary>
    Task<Veterinarian?> GetByIdAsync(int id);

    /// <summary>Giriş yapan kullanıcı bir veteriner hesabına bağlıysa o veterinerin Id'si.</summary>
    Task<int?> GetCurrentVeterinarianIdAsync();

    /// <summary>
    /// Giriş yapan veterinerin kendi kaydı (klinik, çalışma saatleri ve hizmetleriyle).
    /// Id dışarıdan alınmadığı için başka bir hekimin kaydı bu yolla okunamaz.
    /// </summary>
    Task<Veterinarian?> GetCurrentVeterinarianAsync();

    /// <summary>
    /// Veteriner kaydı oluşturur. <paramref name="serviceItemIds"/> verebildiği hizmetlerdir (aynı klinikten olmalı).
    /// <paramref name="newAccount"/> verilirse "Veteriner" rolünde yeni bir giriş hesabı açılıp kayda bağlanır.
    /// </summary>
    Task<ServiceResult<Veterinarian>> CreateAsync(
        Veterinarian veterinarian,
        IReadOnlyCollection<int>? serviceItemIds = null,
        NewVetAccountDto? newAccount = null);

    /// <summary>
    /// Veteriner kaydını günceller. <paramref name="serviceItemIds"/> null ise hizmet listesine dokunulmaz
    /// (yalnızca klinik değiştiyse yeni klinikte olmayan hizmetler çıkarılır).
    /// </summary>
    Task<ServiceResult> UpdateAsync(
        Veterinarian veterinarian,
        IReadOnlyCollection<int>? serviceItemIds = null,
        NewVetAccountDto? newAccount = null);

    Task<ServiceResult> DeleteAsync(int id);

    /// <summary>
    /// Bir veteriner kaydına bağlanabilecek hesaplar: "Veteriner" rolünde olup başka bir veterinere
    /// bağlı olmayanlar (düzenlenen veterinerin kendi hesabı dahil). Yalnızca Admin görebilir.
    /// </summary>
    Task<List<UserAccountOptionDto>> GetLinkableUserAccountsAsync(int? veterinarianId = null);

    /// <summary>
    /// Randevu formu için: seçilen hizmeti verebilen, aktif ve kliniği aktif olan veterinerler.
    /// Hizmet pasifse boş liste döner.
    /// </summary>
    Task<List<Veterinarian>> GetBookableForServiceAsync(int serviceItemId);

    /// <summary>Veteriner bu hizmeti verebiliyor mu? (Randevu oluştururken kontrol edilir.)</summary>
    Task<bool> CanProvideServiceAsync(int veterinarianId, int serviceItemId);

    // ---------------------------------------------------------------- Çalışma saatleri

    Task<List<VetAvailability>> GetAvailabilitiesAsync(int veterinarianId);

    /// <summary>Tüm (veya bir veterinerin) çalışma saatleri; veteriner ve klinik bilgisiyle, hafta sırasına göre.</summary>
    Task<List<VetAvailability>> GetAllAvailabilitiesAsync(int? veterinarianId = null);

    /// <summary>Tek kayıt. Admin veya kaydın sahibi veteriner dışındakiler için NotFound döner (IDOR).</summary>
    Task<ServiceResult<VetAvailability>> GetAvailabilityByIdAsync(int availabilityId);

    Task<ServiceResult<VetAvailability>> AddAvailabilityAsync(VetAvailability availability);
    Task<ServiceResult> UpdateAvailabilityAsync(VetAvailability availability);
    Task<ServiceResult> RemoveAvailabilityAsync(int availabilityId);

    /// <summary>
    /// Veterinerin verilen gündeki çalışma aralıkları; kliniğin açılış/kapanış saatleriyle
    /// kesiştirilmiş halde döner. Veteriner veya klinik pasifse boş liste döner.
    /// </summary>
    Task<List<TimeWindow>> GetWorkingWindowsAsync(int veterinarianId, DateOnly date);

    /// <summary>[start, end) aralığı veterinerin tek bir çalışma aralığının tamamen içinde mi?</summary>
    Task<bool> IsWithinWorkingHoursAsync(int veterinarianId, DateTime start, DateTime end);
}
