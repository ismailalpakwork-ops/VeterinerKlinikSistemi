using System.ComponentModel;
using ModelContextProtocol.Server;
using VeterinerKlinikSistemi.DTOs;
using VeterinerKlinikSistemi.Services;

namespace VeterinerKlinikSistemi.McpTools;

/// <summary>
/// Aşı takvimi aracı. Yalnızca giriş yapan kullanıcının kendi hayvanları
/// (IPetService.FindMyPetByNameAsync + IVaccineService.GetMyScheduleAsync).
/// </summary>
[McpServerToolType]
public class VaccineTools
{
    private readonly IVaccineService _vaccineService;
    private readonly IPetService _petService;

    public VaccineTools(IVaccineService vaccineService, IPetService petService)
    {
        _vaccineService = vaccineService;
        _petService = petService;
    }

    [McpServerTool(Name = "asi_takvimi", Title = "Aşı takvimi", ReadOnly = true, Idempotent = true, OpenWorld = false)]
    [Description("Kullanıcının hayvanlarının yaklaşan ve gecikmiş aşılarını döner. Her aşı için son uygulama (geçmiş) ve sıradaki doz tarihi, " +
                 "kalan gün sayısı (negatifse gecikmiş) verilir. Hayvan adıyla sorulabilir (ör. hayvanAdi = \"Pamuk\").")]
    public async Task<List<VaccineScheduleItemDto>> AsiTakvimi(
        [Description("İsteğe bağlı: hayvanın adı (ör. Pamuk). Verilirse yalnızca bu hayvanın aşıları döner.")] string? hayvanAdi = null,
        [Description("İsteğe bağlı: yalnızca bu hayvan (hayvanlarimi_listele). hayvanAdi verildiyse kullanılmaz.")] int? hayvanId = null,
        [Description("Kaç gün ilerisine bakılacağı (varsayılan 365, en fazla 365).")] int gunSayisi = 365)
    {
        if (!string.IsNullOrWhiteSpace(hayvanAdi))
            hayvanId = McpHelpers.Unwrap(await _petService.FindMyPetByNameAsync(hayvanAdi)).Id;

        return McpHelpers.Unwrap(await _vaccineService.GetMyScheduleAsync(hayvanId, gunSayisi));
    }
}
