using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinikSistemi.Models;
using VeterinerKlinikSistemi.Models.Entities;
using VeterinerKlinikSistemi.Services;

namespace VeterinerKlinikSistemi.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = AppRoles.Admin)]
public class ClinicsController : AdminControllerBase
{
    private readonly IClinicService _clinicService;

    public ClinicsController(IClinicService clinicService)
    {
        _clinicService = clinicService;
    }

    public async Task<IActionResult> Index() => View(await _clinicService.GetAllAsync());

    public async Task<IActionResult> Details(int id)
    {
        var clinic = await _clinicService.GetByIdAsync(id);
        return clinic is null ? NotFound() : View(clinic);
    }

    public IActionResult Create() => View(new Clinic());

    [HttpPost]
    public async Task<IActionResult> Create(Clinic clinic)
    {
        if (!ModelState.IsValid)
            return View(clinic);

        var result = await _clinicService.CreateAsync(clinic);
        if (result.Succeeded)
        {
            Success($"'{result.Data!.Name}' kliniği eklendi.");
            return RedirectToAction(nameof(Details), new { id = result.Data.Id });
        }

        if (ToHttpFailure(result) is { } failure)
            return failure;

        AddErrors(result);
        return View(clinic);
    }

    public async Task<IActionResult> Edit(int id)
    {
        var clinic = await _clinicService.GetByIdAsync(id);
        return clinic is null ? NotFound() : View(clinic);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, Clinic clinic)
    {
        if (id != clinic.Id)
            return BadRequest();

        if (!ModelState.IsValid)
            return View(clinic);

        var result = await _clinicService.UpdateAsync(clinic);
        if (result.Succeeded)
        {
            Success("Klinik bilgileri güncellendi.");
            return RedirectToAction(nameof(Details), new { id });
        }

        if (ToHttpFailure(result) is { } failure)
            return failure;

        AddErrors(result);
        return View(clinic);
    }

    public async Task<IActionResult> Delete(int id)
    {
        var clinic = await _clinicService.GetByIdAsync(id);
        return clinic is null ? NotFound() : View(clinic);
    }

    [HttpPost, ActionName("Delete")]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var result = await _clinicService.DeleteAsync(id);
        if (result.Succeeded)
        {
            Success("Klinik silindi.");
            return RedirectToAction(nameof(Index));
        }

        if (ToHttpFailure(result) is { } failure)
            return failure;

        Error(result.ErrorMessage);
        return RedirectToAction(nameof(Delete), new { id });
    }
}
