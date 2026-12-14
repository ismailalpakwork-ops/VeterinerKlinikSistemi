using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinikSistemi.DTOs;
using VeterinerKlinikSistemi.Models;
using VeterinerKlinikSistemi.Services;

namespace VeterinerKlinikSistemi.Controllers.Api;

/// <summary>Randevu ve hasta istatistikleri. Sistem geneli veri olduğu için yalnızca Admin.</summary>
[Route("api/statistics")]
[Tags("İstatistikler")]
[Authorize(Roles = AppRoles.Admin)]
public class StatisticsApiController : ApiControllerBase
{
    private readonly IStatisticsService _statisticsService;

    public StatisticsApiController(IStatisticsService statisticsService) => _statisticsService = statisticsService;

    /// <summary>Özet istatistikler: sayılar, durum dağılımı, tür dağılımı, en çok tercih edilen hizmet/veteriner.</summary>
    [HttpGet]
    [ProducesResponseType<StatisticsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<StatisticsDto>> Get()
    {
        var result = await _statisticsService.GetSummaryAsync();
        return result.Succeeded ? Ok(result.Data) : Failure(result);
    }
}
