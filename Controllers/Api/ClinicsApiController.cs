using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinikSistemi.DTOs.Api;
using VeterinerKlinikSistemi.Services;

namespace VeterinerKlinikSistemi.Controllers.Api;

/// <summary>Klinik bilgileri (herkese açık, yalnızca aktif klinikler).</summary>
[Route("api/clinics")]
[Tags("Klinikler")]
[AllowAnonymous]
public class ClinicsApiController : ApiControllerBase
{
    private readonly IClinicService _clinicService;

    public ClinicsApiController(IClinicService clinicService) => _clinicService = clinicService;

    /// <summary>Aktif klinikleri listeler.</summary>
    [HttpGet]
    [ProducesResponseType<List<ClinicDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<ClinicDto>>> GetAll()
    {
        var clinics = await _clinicService.GetAllAsync(onlyActive: true);
        return Ok(clinics.Select(c => c.ToDto()).ToList());
    }

    /// <summary>Tek bir klinik.</summary>
    /// <param name="id">Klinik Id'si.</param>
    [HttpGet("{id:int}")]
    [ProducesResponseType<ClinicDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ClinicDto>> GetById(int id)
    {
        var clinic = await _clinicService.GetByIdAsync(id);
        if (clinic is null || !clinic.IsActive)
            return NotFoundProblem("Klinik bulunamadı.");

        return Ok(clinic.ToDto());
    }
}
