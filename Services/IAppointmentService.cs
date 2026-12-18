using VeterinerKlinikSistemi.DTOs;
using VeterinerKlinikSistemi.Models.Entities;

namespace VeterinerKlinikSistemi.Services;

/// <summary>
/// Randevu iş mantığı: müsait saat hesabı, çakışma kontrolü, oluşturma ve durum yönetimi.
/// Listeleme kapsamı: Admin tümü, Uye kendi hayvanlarının, Veteriner kendisine alınmış randevular.
/// </summary>
public interface IAppointmentService
{
    Task<List<Appointment>> GetAppointmentsAsync(AppointmentFilter? filter = null);
    Task<ServiceResult<Appointment>> GetByIdAsync(int id);

    /// <summary>
    /// Veterinerin verilen gündeki, seçilen hizmetin süresine uygun boş saatleri.
    /// Çalışma saatleri, klinik saatleri, geçmiş saatler ve mevcut randevular dikkate alınır.
    /// </summary>
    Task<ServiceResult<List<TimeSlotDto>>> GetAvailableSlotsAsync(int veterinarianId, int serviceItemId, DateOnly date);

    /// <summary>
    /// Verilen gün ve hizmet için müsait (mesaisi uygun ve randevusu çakışmayan) veterinerler,
    /// boş saatleriyle birlikte. Klinik ve saat verilirse sonuç onlara göre daraltılır.
    /// Hizmet yoksa NotFound; hizmet seçilen klinikte verilmiyorsa veya tarih aralık dışındaysa Invalid döner.
    /// </summary>
    Task<ServiceResult<List<AvailableVeterinarian>>> FindAvailableVeterinariansAsync(AvailableVeterinarianQuery query);

    /// <summary>
    /// Veterinerin [start, end) aralığında iptal edilmemiş bir randevusu var mı?
    /// Kural: NewStart &lt; ExistingEnd &amp;&amp; NewEnd &gt; ExistingStart
    /// </summary>
    Task<bool> HasConflictAsync(int veterinarianId, DateTime start, DateTime end, int? excludeAppointmentId = null);

    Task<ServiceResult<Appointment>> CreateAsync(AppointmentCreateDto dto);
    Task<ServiceResult> UpdateStatusAsync(int id, AppointmentStatus newStatus);
    Task<ServiceResult> CancelAsync(int id);
    Task<ServiceResult> DeleteAsync(int id);

    // ---------------------------------------------------------------- Veteriner paneli
    // Bu metotlar YALNIZCA giriş yapan veterinerin kendi randevularıyla çalışır
    // (Appointment.VeterinarianId == hesabına bağlı veteriner kaydı). Başka bir hekimin
    // randevusunun Id'si verilirse kayıt hiç yokmuş gibi NotFound döner (IDOR koruması).

    /// <summary>Hekimin kendi randevuları; filtredeki VeterinarianId yok sayılır.</summary>
    Task<ServiceResult<List<Appointment>>> GetMyVetAppointmentsAsync(AppointmentFilter? filter = null);

    Task<ServiceResult<Appointment>> GetMyVetAppointmentByIdAsync(int id);

    Task<ServiceResult<VetDashboardDto>> GetMyVetDashboardAsync();

    /// <summary>Beklemede → Onaylandı. Saati geçmiş randevu onaylanamaz.</summary>
    Task<ServiceResult> ConfirmAsync(int id);

    /// <summary>Beklemede / Onaylandı → İptal Edildi (ret). Gerekçe opsiyoneldir.</summary>
    Task<ServiceResult> RejectAsync(int id, string? reason);

    /// <summary>Onaylandı → Tamamlandı. Randevu saati gelmeden yapılamaz.</summary>
    Task<ServiceResult> CompleteAsync(int id);

    /// <summary>Tamamlanmış randevuya muayene notu, teşhis ve tedavi özeti girer / günceller.</summary>
    Task<ServiceResult> SaveExaminationAsync(int id, ExaminationDto dto);

    // ---------------------------------------------------------------- Admin paneli
    // Listeleme ve detay için GetAppointmentsAsync / GetByIdAsync (Admin kapsamı: tümü), silme için
    // DeleteAsync kullanılır. Aşağıdaki geçişler veteriner panelindeki kuralların aynısıdır, ancak
    // herhangi bir hekimin randevusuna uygulanabilir; Admin değilse Forbidden döner.

    /// <summary>Beklemede → Onaylandı (saati geçmemiş randevu).</summary>
    Task<ServiceResult> AdminConfirmAsync(int id);

    /// <summary>Beklemede / Onaylandı → İptal Edildi. Yönetici iptalinde gerekçe zorunludur.</summary>
    Task<ServiceResult> AdminRejectAsync(int id, string? reason);

    /// <summary>Onaylandı → Tamamlandı (randevu saati gelmiş olmalı).</summary>
    Task<ServiceResult> AdminCompleteAsync(int id);

    /// <summary>Yönetici: bekleyen/onaylı ileri tarihli randevunun veterinerini, hizmetini, zamanını ve notunu değiştirir.</summary>
    Task<ServiceResult> AdminUpdateAsync(int id, AppointmentUpdateDto dto);

    // ---------------------------------------------------------------- Üye paneli (hayvan sahibi)
    // Bu metotlar rolden bağımsız olarak YALNIZCA giriş yapan kullanıcının kendi hayvanlarına ait
    // randevularla çalışır (Appointment.Pet.OwnerId == UserId). Admin veya veteriner olsa bile
    // başkasının randevusu bu kapsamda görünmez; başka bir Id verilirse NotFound döner (IDOR).

    Task<List<Appointment>> GetOwnerAppointmentsAsync(AppointmentFilter? filter = null);

    Task<ServiceResult<Appointment>> GetOwnerAppointmentByIdAsync(int id);

    Task<OwnerDashboardDto> GetOwnerDashboardAsync();

    /// <summary>
    /// Kullanıcının kendi hayvanı için randevu oluşturur. CreateAsync ile aynı kurallar uygulanır:
    /// veteriner/hizmet uygunluğu, çalışma saatleri, veteriner ve hayvan için çakışma kontrolü.
    /// </summary>
    Task<ServiceResult<Appointment>> CreateOwnerAppointmentAsync(AppointmentCreateDto dto);

    /// <summary>Beklemede / Onaylandı durumundaki, saati gelmemiş kendi randevusunu iptal eder.</summary>
    Task<ServiceResult> CancelOwnerAppointmentAsync(int id, string? reason);
}
