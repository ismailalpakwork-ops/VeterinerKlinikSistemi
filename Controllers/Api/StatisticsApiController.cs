using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinikSistemi.DTOs;
using VeterinerKlinikSistemi.Models;
using VeterinerKlinikSistemi.Services;

namespace VeterinerKlinikSistemi.Controllers.Api;

/// <summary>Randevu ve hasta istatistikleri. Sistem geneli veri olduğu için yalnızca Admin.</summary>
[Route("api/statistics")]
[Tags("İstatistikler")]
[Authorize(Roles = AppRoles.Admin, AuthenticationSchemes = CookieOrBearer)]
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

    /// <summary>
    /// Hizmet türüne göre randevu sayısı ve ciro raporu (LINQ GroupBy). Ciro, tamamlanan randevuların
    /// oluşturulduğu andaki ücretlerinin toplamıdır; sonuç ciroya göre azalan sıralanır.
    /// </summary>
    /// <param name="from">İsteğe bağlı başlangıç günü (yyyy-MM-dd), randevu tarihine göre.</param>
    /// <param name="to">İsteğe bağlı bitiş günü (yyyy-MM-dd), bu gün dahil.</param>
    [HttpGet("services")]
    [ProducesResponseType<List<ServiceReportItemDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<List<ServiceReportItemDto>>> GetServiceReport(
        [FromQuery] DateOnly? from, [FromQuery] DateOnly? to)
    {
        var result = await _statisticsService.GetServiceReportAsync(from, to);
        return result.Succeeded ? Ok(result.Data) : Failure(result);
    }
}
