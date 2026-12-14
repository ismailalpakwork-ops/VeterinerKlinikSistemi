using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinikSistemi.DTOs.Api;
using VeterinerKlinikSistemi.Services;

namespace VeterinerKlinikSistemi.Controllers.Api;

/// <summary>Klinik hizmetleri (muayene, aşı vb.). Herkese açık, yalnızca aktif hizmetler.</summary>
[Route("api/services")]
[Tags("Hizmetler")]
[AllowAnonymous]
public class ServicesApiController : ApiControllerBase
{
    private readonly IServiceItemService _serviceItemService;
    private readonly IClinicService _clinicService;

    public ServicesApiController(IServiceItemService serviceItemService, IClinicService clinicService)
    {
        _serviceItemService = serviceItemService;
        _clinicService = clinicService;
    }

    /// <summary>Aktif hizmetleri listeler; isteğe bağlı olarak kliniğe göre filtreler.</summary>
    /// <param name="clinicId">Yalnızca bu klinikte verilen hizmetler.</param>
    [HttpGet]
    [ProducesResponseType<List<ServiceItemDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<List<ServiceItemDto>>> GetAll([FromQuery] int? clinicId)
    {
        if (clinicId is not null && await _clinicService.GetByIdAsync(clinicId.Value) is not { IsActive: true })
            return NotFoundProblem("Klinik bulunamadı.");

        var services = await _serviceItemService.GetAllAsync(clinicId, onlyActive: true);
        return Ok(services.Select(s => s.ToDto()).ToList());
    }

    /// <summary>Tek bir hizmet.</summary>
    /// <param name="id">Hizmet Id'si.</param>
    [HttpGet("{id:int}")]
    [ProducesResponseType<ServiceItemDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ServiceItemDto>> GetById(int id)
    {
        var service = await _serviceItemService.GetByIdAsync(id);
        if (service is null || !service.IsActive || service.Clinic is not { IsActive: true })
            return NotFoundProblem("Hizmet bulunamadı.");

        return Ok(service.ToDto());
    }
}
