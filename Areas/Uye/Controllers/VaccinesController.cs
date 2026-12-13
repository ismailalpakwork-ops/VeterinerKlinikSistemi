using Microsoft.AspNetCore.Mvc;
using VeterinerKlinikSistemi.Areas.Uye.Models;
using VeterinerKlinikSistemi.Services;

namespace VeterinerKlinikSistemi.Areas.Uye.Controllers;

/// <summary>Kullanıcının tüm hayvanlarının aşı takvimi: gecikmiş ve yaklaşan dozlar.</summary>
public class VaccinesController : MemberPanelControllerBase
{
    private static readonly int[] AllowedRanges = [30, 90, 180, 365];

    private readonly IVaccineService _vaccineService;
    private readonly IPetService _petService;

    public VaccinesController(IVaccineService vaccineService, IPetService petService)
    {
        _vaccineService = vaccineService;
        _petService = petService;
    }

    // GET /Uye/Vaccines?days=90&petId=3
    public async Task<IActionResult> Index(int days = 90, int? petId = null)
    {
        if (!AllowedRanges.Contains(days))
            days = 90;

        var result = await _vaccineService.GetMyScheduleAsync(petId, days);
        if (!result.Succeeded)
            return ToHttpFailure(result) ?? BadRequest();

        return View(new VaccineScheduleViewModel
        {
            Days = days,
            PetId = petId,
            Ranges = AllowedRanges,
            Pets = await _petService.GetMyPetsAsync(),
            Items = result.Data!
        });
    }
}
