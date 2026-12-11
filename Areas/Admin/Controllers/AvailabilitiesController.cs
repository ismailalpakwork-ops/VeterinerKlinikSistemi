using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VeterinerKlinikSistemi.Models;
using VeterinerKlinikSistemi.Models.Entities;
using VeterinerKlinikSistemi.Services;

namespace VeterinerKlinikSistemi.Areas.Admin.Controllers;

/// <summary>Veterinerlerin haftalık çalışma saatleri (müsaitlik) yönetimi.</summary>
[Area("Admin")]
[Authorize(Roles = AppRoles.Admin)]
public class AvailabilitiesController : AdminControllerBase
{
    private readonly IVeterinarianService _veterinarianService;

    public AvailabilitiesController(IVeterinarianService veterinarianService)
    {
        _veterinarianService = veterinarianService;
    }

    public async Task<IActionResult> Index(int? veterinarianId)
    {
        ViewBag.VeterinarianFilter = new SelectList(
            await _veterinarianService.GetAllAsync(), "Id", "FullName", veterinarianId);
        ViewBag.SelectedVeterinarianId = veterinarianId;
        return View(await _veterinarianService.GetAllAvailabilitiesAsync(veterinarianId));
    }

    public async Task<IActionResult> Details(int id)
    {
        var result = await _veterinarianService.GetAvailabilityByIdAsync(id);
        return result.Succeeded ? View(result.Data) : NotFound();
    }

    public async Task<IActionResult> Create(int? veterinarianId)
    {
        var model = new VetAvailability
        {
            VeterinarianId = veterinarianId ?? 0,
            DayOfWeek = DayOfWeek.Monday,
            StartTime = new TimeOnly(9, 0),
            EndTime = new TimeOnly(17, 0)
        };
        await LoadOptionsAsync();
        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> Create(VetAvailability availability)
    {
        if (ModelState.IsValid)
        {
            var result = await _veterinarianService.AddAvailabilityAsync(availability);
            if (result.Succeeded)
            {
                Success($"{result.Data!.DayOfWeek.ToTurkish()} {result.Data.StartTime:HH\\:mm}-{result.Data.EndTime:HH\\:mm} çalışma aralığı eklendi.");
                return RedirectToAction(nameof(Index), new { veterinarianId = availability.VeterinarianId });
            }

            if (ToHttpFailure(result) is { } failure)
                return failure;

            AddErrors(result);
        }

        await LoadOptionsAsync();
        return View(availability);
    }

    public async Task<IActionResult> Edit(int id)
    {
        var result = await _veterinarianService.GetAvailabilityByIdAsync(id);
        if (!result.Succeeded)
            return NotFound();

        await LoadOptionsAsync();
        return View(result.Data);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, VetAvailability availability)
    {
        if (id != availability.Id)
            return BadRequest();

        if (ModelState.IsValid)
        {
            var result = await _veterinarianService.UpdateAvailabilityAsync(availability);
            if (result.Succeeded)
            {
                Success("Çalışma aralığı güncellendi.");
                return RedirectToAction(nameof(Index), new { veterinarianId = availability.VeterinarianId });
            }

            if (ToHttpFailure(result) is { } failure)
                return failure;

            AddErrors(result);
        }

        await LoadOptionsAsync();
        return View(availability);
    }

    public async Task<IActionResult> Delete(int id)
    {
        var result = await _veterinarianService.GetAvailabilityByIdAsync(id);
        return result.Succeeded ? View(result.Data) : NotFound();
    }

    [HttpPost, ActionName("Delete")]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var existing = await _veterinarianService.GetAvailabilityByIdAsync(id);
        var result = await _veterinarianService.RemoveAvailabilityAsync(id);
        if (result.Succeeded)
        {
            Success("Çalışma aralığı silindi.");
            return RedirectToAction(nameof(Index), new { veterinarianId = existing.Data?.VeterinarianId });
        }

        if (ToHttpFailure(result) is { } failure)
            return failure;

        Error(result.ErrorMessage);
        return RedirectToAction(nameof(Index));
    }

    /// <summary>Veteriner listesi; görünümde kliniğin açık olduğu saatler ipucu olarak gösterilir.</summary>
    private async Task LoadOptionsAsync() =>
        ViewBag.Veterinarians = await _veterinarianService.GetAllAsync();
}
