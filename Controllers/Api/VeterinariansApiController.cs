using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinikSistemi.DTOs;
using VeterinerKlinikSistemi.DTOs.Api;
using VeterinerKlinikSistemi.Services;

namespace VeterinerKlinikSistemi.Controllers.Api;

/// <summary>
/// Veteriner listesi, müsait veteriner araması ve boş saatler (herkese açık).
/// Çakışma/müsaitlik hesabı tamamen Service katmanında yapılır; controller yalnızca
/// parametreleri alır ve sonucu DTO'ya çevirir.
/// </summary>
[Route("api/veterinarians")]
[Tags("Veterinerler")]
[AllowAnonymous]
public class VeterinariansApiController : ApiControllerBase
{
    private readonly IVeterinarianService _veterinarianService;
    private readonly IAppointmentService _appointmentService;

    public VeterinariansApiController(IVeterinarianService veterinarianService, IAppointmentService appointmentService)
    {
        _veterinarianService = veterinarianService;
        _appointmentService = appointmentService;
    }

    /// <summary>Aktif veterinerleri listeler; kliniğe ve verebildiği hizmete göre filtrelenebilir.</summary>
    /// <param name="clinicId">Yalnızca bu klinikte çalışan veterinerler.</param>
    /// <param name="serviceItemId">Yalnızca bu hizmeti verebilen veterinerler.</param>
    [HttpGet]
    [ProducesResponseType<List<VeterinarianDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<VeterinarianDto>>> GetAll([FromQuery] int? clinicId, [FromQuery] int? serviceItemId)
    {
        var vets = await _veterinarianService.GetAllAsync(clinicId, onlyActive: true, serviceItemId);
        return Ok(vets.Select(v => v.ToDto()).ToList());
    }

    /// <summary>Tek bir veteriner; verdiği hizmetler ve haftalık çalışma saatleriyle.</summary>
    /// <param name="id">Veteriner Id'si.</param>
    [HttpGet("{id:int}")]
    [ProducesResponseType<VeterinarianDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<VeterinarianDetailDto>> GetById(int id)
    {
        var vet = await _veterinarianService.GetByIdAsync(id);
        if (vet is null || !vet.IsActive || vet.Clinic is not { IsActive: true })
            return NotFoundProblem("Veteriner bulunamadı.");

        return Ok(vet.ToDetailDto());
    }

    /// <summary>
    /// Belirli bir gün ve hizmet için müsait (mesaisi uygun, randevusu çakışmayan) veterinerleri
    /// boş saatleriyle birlikte döner. Klinik ve saat isteğe bağlı daraltmadır.
    /// </summary>
    /// <param name="serviceItemId">Hizmet Id'si (zorunlu; süre buna göre hesaplanır).</param>
    /// <param name="date">Gün, yyyy-MM-dd (zorunlu).</param>
    /// <param name="clinicId">Yalnızca bu klinik.</param>
    /// <param name="time">Yalnızca bu saatte (HH:mm) boş olan veterinerler.</param>
    [HttpGet("available")]
    [ProducesResponseType<List<AvailableVeterinarianDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<List<AvailableVeterinarianDto>>> GetAvailable(
        [FromQuery, Required(ErrorMessage = "serviceItemId zorunludur."), Range(1, int.MaxValue)] int? serviceItemId,
        [FromQuery, Required(ErrorMessage = "date zorunludur (yyyy-MM-dd).")] DateOnly? date,
        [FromQuery] int? clinicId,
        [FromQuery] TimeOnly? time)
    {
        var result = await _appointmentService.FindAvailableVeterinariansAsync(new AvailableVeterinarianQuery
        {
            ServiceItemId = serviceItemId!.Value,
            Date = date!.Value,
            ClinicId = clinicId,
            Time = time
        });

        if (!result.Succeeded)
            return Failure(result);

        return Ok(result.Data!.Select(a => a.ToDto()).ToList());
    }

    /// <summary>Bir veterinerin seçilen gün ve hizmet için boş randevu saatleri.</summary>
    /// <param name="id">Veteriner Id'si.</param>
    /// <param name="serviceItemId">Hizmet Id'si (zorunlu).</param>
    /// <param name="date">Gün, yyyy-MM-dd (zorunlu).</param>
    [HttpGet("{id:int}/slots")]
    [ProducesResponseType<List<TimeSlotDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<List<TimeSlotDto>>> GetSlots(
        int id,
        [FromQuery, Required(ErrorMessage = "serviceItemId zorunludur."), Range(1, int.MaxValue)] int? serviceItemId,
        [FromQuery, Required(ErrorMessage = "date zorunludur (yyyy-MM-dd).")] DateOnly? date)
    {
        var result = await _appointmentService.GetAvailableSlotsAsync(id, serviceItemId!.Value, date!.Value);
        if (!result.Succeeded)
            return Failure(result);

        return Ok(result.Data);
    }
}
