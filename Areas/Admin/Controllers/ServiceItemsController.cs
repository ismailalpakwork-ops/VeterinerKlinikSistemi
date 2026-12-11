using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VeterinerKlinikSistemi.Models;
using VeterinerKlinikSistemi.Models.Entities;
using VeterinerKlinikSistemi.Services;

namespace VeterinerKlinikSistemi.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = AppRoles.Admin)]
public class ServiceItemsController : AdminControllerBase
{
    private readonly IServiceItemService _serviceItemService;
    private readonly IClinicService _clinicService;

    public ServiceItemsController(IServiceItemService serviceItemService, IClinicService clinicService)
    {
        _serviceItemService = serviceItemService;
        _clinicService = clinicService;
    }

    public async Task<IActionResult> Index(int? clinicId)
    {
        ViewBag.ClinicFilter = new SelectList(await _clinicService.GetAllAsync(), "Id", "Name", clinicId);
        ViewBag.SelectedClinicId = clinicId;
        return View(await _serviceItemService.GetAllAsync(clinicId));
    }

    public async Task<IActionResult> Details(int id)
    {
        var item = await _serviceItemService.GetByIdAsync(id);
        return item is null ? NotFound() : View(item);
    }

    public async Task<IActionResult> Create(int? clinicId)
    {
        var item = new ServiceItem { ClinicId = clinicId ?? 0 };
        await LoadClinicsAsync(item.ClinicId);
        return View(item);
    }

    [HttpPost]
    public async Task<IActionResult> Create(ServiceItem item)
    {
        if (ModelState.IsValid)
        {
            var result = await _serviceItemService.CreateAsync(item);
            if (result.Succeeded)
            {
                Success($"'{result.Data!.Name}' hizmeti eklendi. Hizmeti verebilecek veterinerleri veteriner düzenleme ekranından seçebilirsiniz.");
                return RedirectToAction(nameof(Details), new { id = result.Data.Id });
            }

            if (ToHttpFailure(result) is { } failure)
                return failure;

            AddErrors(result);
        }

        await LoadClinicsAsync(item.ClinicId);
        return View(item);
    }

    public async Task<IActionResult> Edit(int id)
    {
        var item = await _serviceItemService.GetByIdAsync(id);
        if (item is null)
            return NotFound();

        await LoadClinicsAsync(item.ClinicId);
        return View(item);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, ServiceItem item)
    {
        if (id != item.Id)
            return BadRequest();

        if (ModelState.IsValid)
        {
            var result = await _serviceItemService.UpdateAsync(item);
            if (result.Succeeded)
            {
                Success("Hizmet güncellendi.");
                return RedirectToAction(nameof(Details), new { id });
            }

            if (ToHttpFailure(result) is { } failure)
                return failure;

            AddErrors(result);
        }

        await LoadClinicsAsync(item.ClinicId);
        return View(item);
    }

    public async Task<IActionResult> Delete(int id)
    {
        var item = await _serviceItemService.GetByIdAsync(id);
        return item is null ? NotFound() : View(item);
    }

    [HttpPost, ActionName("Delete")]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var result = await _serviceItemService.DeleteAsync(id);
        if (result.Succeeded)
        {
            Success("Hizmet silindi.");
            return RedirectToAction(nameof(Index));
        }

        if (ToHttpFailure(result) is { } failure)
            return failure;

        Error(result.ErrorMessage);
        return RedirectToAction(nameof(Delete), new { id });
    }

    private async Task LoadClinicsAsync(int selectedClinicId) =>
        ViewBag.ClinicId = new SelectList(await _clinicService.GetAllAsync(), "Id", "Name", selectedClinicId);
}
