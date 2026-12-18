using System.ComponentModel;
using ModelContextProtocol.Server;
using VeterinerKlinikSistemi.DTOs;
using VeterinerKlinikSistemi.Services;

namespace VeterinerKlinikSistemi.McpTools;

/// <summary>
/// Aşı takvimi aracı: hayvanın aşı geçmişi ve yaklaşan dozları. Yalnızca giriş yapan kullanıcının kendi hayvanları
/// (IPetService.FindMyPetByNameAsync + IVaccineService.GetMyVaccineHistoryAsync; REST API ile aynı servis metodu).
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
    [Description("Evcil hayvanın geçmiş ve yaklaşan aşılarını döner: history = yapılmış tüm aşılar (yeniden eskiye), " +
                 "upcoming = sıradaki dozlar ve kalan gün sayısı (negatifse gecikmiş). Hayvan adıyla sorulabilir " +
                 "(ör. \"Pamuk'un bir sonraki aşısı ne zaman?\" için hayvanAdi = \"Pamuk\"). Ad verilmezse kullanıcının tüm hayvanları döner.")]
    public async Task<List<PetVaccineHistoryDto>> AsiTakvimi(
        [Description("İsteğe bağlı: hayvanın adı (ör. Pamuk). Verilirse yalnızca bu hayvanın aşıları döner.")] string? hayvanAdi = null,
        [Description("İsteğe bağlı: yalnızca bu hayvan (hayvanlarimi_listele). hayvanAdi verildiyse kullanılmaz.")] int? hayvanId = null,
        [Description("Yaklaşan dozlar için kaç gün ilerisine bakılacağı (varsayılan 365, en fazla 365).")] int gunSayisi = 365)
    {
        if (!string.IsNullOrWhiteSpace(hayvanAdi))
            hayvanId = McpHelpers.Unwrap(await _petService.FindMyPetByNameAsync(hayvanAdi)).Id;

        return McpHelpers.Unwrap(await _vaccineService.GetMyVaccineHistoryAsync(hayvanId, gunSayisi));
    }
}
