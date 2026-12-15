using System.ComponentModel;
using ModelContextProtocol;
using ModelContextProtocol.Server;
using VeterinerKlinikSistemi.DTOs;
using VeterinerKlinikSistemi.DTOs.Api;
using VeterinerKlinikSistemi.Services;

namespace VeterinerKlinikSistemi.McpTools;

/// <summary>
/// Klinik kataloğu ve müsaitlik araçları (salt okunur). Müsaitlik ve çakışma hesabı
/// IAppointmentService içinde yapılır; araçlar yalnızca parametreyi alır ve DTO döner.
/// </summary>
[McpServerToolType]
public class CatalogTools
{
    private readonly IClinicService _clinicService;
    private readonly IServiceItemService _serviceItemService;
    private readonly IAppointmentService _appointmentService;

    public CatalogTools(
        IClinicService clinicService,
        IServiceItemService serviceItemService,
        IAppointmentService appointmentService)
    {
        _clinicService = clinicService;
        _serviceItemService = serviceItemService;
        _appointmentService = appointmentService;
    }

    [McpServerTool(Name = "klinikleri_listele", Title = "Klinikleri listele", ReadOnly = true, Idempotent = true, OpenWorld = false)]
    [Description("Aktif veteriner kliniklerini adres, telefon ve açılış/kapanış saatleriyle listeler.")]
    public async Task<List<ClinicDto>> KlinikleriListele()
    {
        var clinics = await _clinicService.GetAllAsync(onlyActive: true);
        return clinics.Select(c => c.ToDto()).ToList();
    }

    [McpServerTool(Name = "hizmetleri_listele", Title = "Hizmetleri listele", ReadOnly = true, Idempotent = true, OpenWorld = false)]
    [Description("Aktif klinik hizmetlerini (muayene, aşı vb.) süre ve ücretiyle listeler. Randevu için gereken hizmet Id'si buradan alınır.")]
    public async Task<List<ServiceItemDto>> HizmetleriListele(
        [Description("İsteğe bağlı: yalnızca bu kliniğin hizmetleri.")] int? klinikId = null)
    {
        if (klinikId is not null && await _clinicService.GetByIdAsync(klinikId.Value) is not { IsActive: true })
            throw new McpException("Bulunamadı: Klinik bulunamadı.");

        var services = await _serviceItemService.GetAllAsync(klinikId, onlyActive: true);
        return services
            .Where(s => s.Clinic is null || s.Clinic.IsActive)
            .Select(s => s.ToDto())
            .ToList();
    }

    [McpServerTool(Name = "musait_veterinerleri_bul", Title = "Müsait veterinerleri bul", ReadOnly = true, Idempotent = true, OpenWorld = false)]
    [Description("Verilen gün ve hizmet için mesaisi uygun ve randevusu çakışmayan veterinerleri boş saatleriyle döner. " +
                 "Klinik ve saat verilirse sonuç daraltılır.")]
    public async Task<List<AvailableVeterinarianDto>> MusaitVeterinerleriBul(
        [Description("Hizmet Id'si (hizmetleri_listele).")] int hizmetId,
        [Description("Gün, yyyy-MM-dd biçiminde.")] string tarih,
        [Description("İsteğe bağlı: yalnızca bu klinik.")] int? klinikId = null,
        [Description("İsteğe bağlı: yalnızca bu saatte (HH:mm) boş olan veterinerler.")] string? saat = null)
    {
        var result = await _appointmentService.FindAvailableVeterinariansAsync(new AvailableVeterinarianQuery
        {
            ServiceItemId = hizmetId,
            Date = McpHelpers.ParseDate(tarih, nameof(tarih)),
            ClinicId = klinikId,
            Time = string.IsNullOrWhiteSpace(saat) ? null : McpHelpers.ParseTime(saat, nameof(saat))
        });

        return McpHelpers.Unwrap(result).Select(a => a.ToDto()).ToList();
    }

    [McpServerTool(Name = "uygun_saatler", Title = "Uygun saatler", ReadOnly = true, Idempotent = true, OpenWorld = false)]
    [Description("Bir veterinerin seçilen gün ve hizmet için boş randevu saatlerini döner. " +
                 "Çalışma saatleri, klinik saatleri, geçmiş saatler ve mevcut randevular (çakışma) dikkate alınır.")]
    public async Task<List<TimeSlotDto>> UygunSaatler(
        [Description("Veteriner Id'si.")] int veterinerId,
        [Description("Hizmet Id'si; randevu süresi buna göre hesaplanır.")] int hizmetId,
        [Description("Gün, yyyy-MM-dd biçiminde.")] string tarih)
    {
        var result = await _appointmentService.GetAvailableSlotsAsync(
            veterinerId, hizmetId, McpHelpers.ParseDate(tarih, nameof(tarih)));

        return McpHelpers.Unwrap(result);
    }
}
