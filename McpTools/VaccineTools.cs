using System.ComponentModel;
using ModelContextProtocol.Server;
using VeterinerKlinikSistemi.DTOs;
using VeterinerKlinikSistemi.Services;

namespace VeterinerKlinikSistemi.McpTools;

/// <summary>Aşı takvimi aracı. Yalnızca giriş yapan kullanıcının kendi hayvanları (IVaccineService.GetMyScheduleAsync).</summary>
[McpServerToolType]
public class VaccineTools
{
    private readonly IVaccineService _vaccineService;

    public VaccineTools(IVaccineService vaccineService) => _vaccineService = vaccineService;

    [McpServerTool(Name = "asi_takvimi", Title = "Aşı takvimi", ReadOnly = true, Idempotent = true, OpenWorld = false)]
    [Description("Kullanıcının hayvanlarının yaklaşan ve gecikmiş aşılarını döner. Her aşı için son uygulama ve sıradaki doz tarihi, " +
                 "kalan gün sayısı (negatifse gecikmiş) verilir.")]
    public async Task<List<VaccineScheduleItemDto>> AsiTakvimi(
        [Description("İsteğe bağlı: yalnızca bu hayvan (hayvanlarimi_listele).")] int? hayvanId = null,
        [Description("Kaç gün ilerisine bakılacağı (varsayılan 30).")] int gunSayisi = 30)
    {
        return McpHelpers.Unwrap(await _vaccineService.GetMyScheduleAsync(hayvanId, gunSayisi));
    }
}
