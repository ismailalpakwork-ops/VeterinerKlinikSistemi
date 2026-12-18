using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinikSistemi.DTOs;
using VeterinerKlinikSistemi.DTOs.Api;
using VeterinerKlinikSistemi.Services;

namespace VeterinerKlinikSistemi.Controllers.Api;

/// <summary>
/// Giriş yapan kullanıcının KENDİ evcil hayvanları ve aşı geçmişleri (IDOR korumalı).
/// Başkasının hayvan Id'si istendiğinde kayıt hiç yokmuş gibi 404 döner.
/// </summary>
[Route("api/pets")]
[Tags("Hayvanlarım")]
[Authorize(AuthenticationSchemes = CookieOrBearer)]
public class PetsApiController : ApiControllerBase
{
    /// <summary>Yaklaşan dozlar için bakılan en uzun süre (gün).</summary>
    private const int UpcomingDays = 365;

    private readonly IPetService _petService;
    private readonly IVaccineService _vaccineService;

    public PetsApiController(IPetService petService, IVaccineService vaccineService)
    {
        _petService = petService;
        _vaccineService = vaccineService;
    }

    /// <summary>Kendi hayvanlarım (ada göre sıralı). Randevu oluştururken gereken petId buradan alınır.</summary>
    [HttpGet]
    [ProducesResponseType<List<PetDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<List<PetDto>>> GetMine()
    {
        var pets = await _petService.GetMyPetsAsync();
        return Ok(pets.Select(p => p.ToDto()).ToList());
    }

    /// <summary>Kendi hayvanlarımdan biri.</summary>
    /// <param name="id">Hayvan Id'si.</param>
    [HttpGet("{id:int}")]
    [ProducesResponseType<PetDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<PetDto>> GetById(int id)
    {
        var result = await _petService.GetMyPetByIdAsync(id);
        return result.Succeeded ? Ok(result.Data!.ToDto()) : Failure(result);
    }

    /// <summary>
    /// Hayvanın aşı geçmişi (tüm kayıtlar, yeniden eskiye) ve önümüzdeki 365 gün içindeki ya da
    /// gecikmiş dozları. Aynı aşı tekrar yapıldıysa sıradaki doz en son uygulamaya göre hesaplanır.
    /// </summary>
    /// <param name="id">Hayvan Id'si.</param>
    [HttpGet("{id:int}/vaccines")]
    [ProducesResponseType<PetVaccineHistoryDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<PetVaccineHistoryDto>> GetVaccines(int id)
    {
        var pet = await _petService.GetMyPetByIdAsync(id);
        if (!pet.Succeeded)
            return Failure(pet);

        var upcoming = await _vaccineService.GetMyScheduleAsync(id, UpcomingDays);
        if (!upcoming.Succeeded)
            return Failure(upcoming);

        var p = pet.Data!;
        return Ok(new PetVaccineHistoryDto(
            p.Id,
            p.Name,
            p.Species,
            p.VaccineRecords
                .OrderByDescending(r => r.AppliedDate)
                .Select(r => r.ToDto())
                .ToList(),
            upcoming.Data!));
    }
}
