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
    /// Veterinerin [start, end) aralığında iptal edilmemiş bir randevusu var mı?
    /// Kural: NewStart &lt; ExistingEnd &amp;&amp; NewEnd &gt; ExistingStart
    /// </summary>
    Task<bool> HasConflictAsync(int veterinarianId, DateTime start, DateTime end, int? excludeAppointmentId = null);

    Task<ServiceResult<Appointment>> CreateAsync(AppointmentCreateDto dto);
    Task<ServiceResult> UpdateStatusAsync(int id, AppointmentStatus newStatus);
    Task<ServiceResult> CancelAsync(int id);
    Task<ServiceResult> DeleteAsync(int id);
}
