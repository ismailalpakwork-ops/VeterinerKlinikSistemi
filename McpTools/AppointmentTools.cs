using System.ComponentModel;
using ModelContextProtocol.Server;
using VeterinerKlinikSistemi.DTOs;
using VeterinerKlinikSistemi.DTOs.Api;
using VeterinerKlinikSistemi.Models.Entities;
using VeterinerKlinikSistemi.Services;

namespace VeterinerKlinikSistemi.McpTools;

/// <summary>
/// Giriş yapan kullanıcının KENDİ hayvanları ve randevuları üzerinde çalışan araçlar.
/// Hepsi Service katmanının "sahip kapsamlı" metotlarını çağırır (Pet.OwnerId == UserId);
/// başka bir kullanıcının hayvan/randevu Id'si verilirse kayıt hiç yokmuş gibi "Bulunamadı" döner (IDOR).
/// Kullanıcı kimliği istemciden alınmaz, Bearer token'dan (HttpContext.User) okunur.
/// </summary>
[McpServerToolType]
public class AppointmentTools
{
    private readonly IAppointmentService _appointmentService;
    private readonly IPetService _petService;

    public AppointmentTools(IAppointmentService appointmentService, IPetService petService)
    {
        _appointmentService = appointmentService;
        _petService = petService;
    }

    [McpServerTool(Name = "hayvanlarimi_listele", Title = "Hayvanlarımı listele", ReadOnly = true, Idempotent = true, OpenWorld = false)]
    [Description("Giriş yapan kullanıcının kayıtlı evcil hayvanlarını listeler. Randevu için gereken hayvan Id'si buradan alınır.")]
    public async Task<List<PetDto>> HayvanlarimiListele()
    {
        var pets = await _petService.GetMyPetsAsync();
        return pets.Select(p => p.ToDto()).ToList();
    }

    [McpServerTool(Name = "randevularimi_listele", Title = "Randevularımı listele", ReadOnly = true, Idempotent = true, OpenWorld = false)]
    [Description("Giriş yapan kullanıcının hayvanlarına ait randevuları (yeniden eskiye) listeler; duruma göre veya yalnızca yaklaşanlar filtrelenebilir.")]
    public async Task<List<AppointmentDto>> RandevularimiListele(
        [Description("İsteğe bağlı durum filtresi: Beklemede, Onaylandi, Tamamlandi veya IptalEdildi.")] AppointmentStatus? durum = null,
        [Description("true ise yalnızca saati gelmemiş randevular.")] bool sadeceYaklasanlar = false,
        [Description("İsteğe bağlı: yalnızca bu hayvanın randevuları.")] int? hayvanId = null)
    {
        var appointments = await _appointmentService.GetOwnerAppointmentsAsync(new AppointmentFilter
        {
            Status = durum,
            OnlyUpcoming = sadeceYaklasanlar,
            PetId = hayvanId
        });

        return appointments.Select(a => a.ToDto()).ToList();
    }

    [McpServerTool(Name = "randevu_olustur", Title = "Randevu oluştur", Destructive = false, Idempotent = false, OpenWorld = false)]
    [Description("Kullanıcının kendi hayvanı için 'Beklemede' durumunda randevu oluşturur. Bitiş saati hizmet süresinden hesaplanır. " +
                 "Geçmiş saat, mesai dışı saat, veterinerin veremediği hizmet veya veteriner/hayvan için çakışan saat reddedilir. " +
                 "Önce uygun_saatler veya musait_veterinerleri_bul ile boş bir saat seçilmesi önerilir.")]
    public async Task<AppointmentDto> RandevuOlustur(
        [Description("Kullanıcının kendi hayvanının Id'si (hayvanlarimi_listele).")] int hayvanId,
        [Description("Veteriner Id'si.")] int veterinerId,
        [Description("Hizmet Id'si.")] int hizmetId,
        [Description("Randevu günü, yyyy-MM-dd.")] string tarih,
        [Description("Başlangıç saati, HH:mm (ör. 14:30).")] string saat,
        [Description("İsteğe bağlı şikayet / not (en fazla 500 karakter).")] string? notlar = null)
    {
        var date = McpHelpers.ParseDate(tarih, nameof(tarih));
        var time = McpHelpers.ParseTime(saat, nameof(saat));

        // Sahiplik, uygunluk, mesai ve çakışma kontrollerinin tamamı servis içinde
        // (Serializable transaction ile) yapılır; MVC ve REST API ile aynı kurallar.
        var result = await _appointmentService.CreateOwnerAppointmentAsync(new AppointmentCreateDto
        {
            PetId = hayvanId,
            VeterinarianId = veterinerId,
            ServiceItemId = hizmetId,
            StartTime = date.ToDateTime(time),
            Notes = notlar
        });

        return McpHelpers.Unwrap(result).ToDto();
    }

    [McpServerTool(Name = "randevu_iptal_et", Title = "Randevu iptal et", Destructive = true, Idempotent = false, OpenWorld = false)]
    [Description("Kullanıcının kendi, saati gelmemiş ve 'Beklemede' veya 'Onaylandi' durumundaki randevusunu iptal eder. " +
                 "İptal edilen saat diğer hastalar için tekrar boşalır.")]
    public async Task<AppointmentDto> RandevuIptalEt(
        [Description("İptal edilecek randevunun Id'si (randevularimi_listele).")] int randevuId,
        [Description("İsteğe bağlı iptal nedeni (en fazla 250 karakter).")] string? neden = null)
    {
        McpHelpers.EnsureSuccess(await _appointmentService.CancelOwnerAppointmentAsync(randevuId, neden));
        return McpHelpers.Unwrap(await _appointmentService.GetOwnerAppointmentByIdAsync(randevuId)).ToDto();
    }
}
