using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinikSistemi.DTOs;
using VeterinerKlinikSistemi.DTOs.Api;
using VeterinerKlinikSistemi.Models.Entities;
using VeterinerKlinikSistemi.Services;

namespace VeterinerKlinikSistemi.Controllers.Api;

/// <summary>
/// Giriş yapan kullanıcının KENDİ hayvanlarına ait randevular (IDOR korumalı).
/// Başkasının randevu Id'si istendiğinde kayıt hiç yokmuş gibi 404 döner.
/// </summary>
[Route("api/appointments")]
[Tags("Randevularım")]
[Authorize(AuthenticationSchemes = CookieOrBearer)]
public class AppointmentsApiController : ApiControllerBase
{
    private readonly IAppointmentService _appointmentService;

    public AppointmentsApiController(IAppointmentService appointmentService) => _appointmentService = appointmentService;

    /// <summary>Kendi randevularım; duruma göre veya yalnızca yaklaşanlar filtrelenebilir.</summary>
    /// <param name="status">Beklemede, Onaylandi, Tamamlandi veya IptalEdildi.</param>
    /// <param name="upcoming">true ise yalnızca saati gelmemiş randevular.</param>
    [HttpGet]
    [ProducesResponseType<List<AppointmentDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<List<AppointmentDto>>> GetMine(
        [FromQuery] AppointmentStatus? status,
        [FromQuery] bool upcoming = false)
    {
        var appointments = await _appointmentService.GetOwnerAppointmentsAsync(
            new AppointmentFilter { Status = status, OnlyUpcoming = upcoming });

        return Ok(appointments.Select(a => a.ToDto()).ToList());
    }

    /// <summary>Kendi randevularımdan biri.</summary>
    /// <param name="id">Randevu Id'si.</param>
    [HttpGet("{id:int}")]
    [ProducesResponseType<AppointmentDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<AppointmentDto>> GetById(int id)
    {
        var result = await _appointmentService.GetOwnerAppointmentByIdAsync(id);
        return result.Succeeded ? Ok(result.Data!.ToDto()) : Failure(result);
    }

    /// <summary>
    /// Kendi hayvanım için randevu oluşturur. Bitiş saati hizmet süresinden hesaplanır;
    /// mesai dışı, geçmiş veya çakışan saat 400/409 ile reddedilir.
    /// </summary>
    [HttpPost]
    [Consumes("application/json")]
    [ProducesResponseType<AppointmentDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<AppointmentDto>> Create([FromBody] AppointmentCreateDto dto)
    {
        var result = await _appointmentService.CreateOwnerAppointmentAsync(dto);
        if (!result.Succeeded)
            return Failure(result);

        var created = result.Data!.ToDto();
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }
}
