using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VeterinerKlinikSistemi.Areas.Admin.Models;
using VeterinerKlinikSistemi.Models;
using VeterinerKlinikSistemi.Services;

namespace VeterinerKlinikSistemi.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = AppRoles.Admin)]
public class VeterinariansController : AdminControllerBase
{
    private readonly IVeterinarianService _veterinarianService;
    private readonly IClinicService _clinicService;
    private readonly IServiceItemService _serviceItemService;

    public VeterinariansController(
        IVeterinarianService veterinarianService,
        IClinicService clinicService,
        IServiceItemService serviceItemService)
    {
        _veterinarianService = veterinarianService;
        _clinicService = clinicService;
        _serviceItemService = serviceItemService;
    }

    public async Task<IActionResult> Index(int? clinicId)
    {
        ViewBag.ClinicFilter = new SelectList(await _clinicService.GetAllAsync(), "Id", "Name", clinicId);
        ViewBag.SelectedClinicId = clinicId;
        return View(await _veterinarianService.GetAllAsync(clinicId));
    }

    public async Task<IActionResult> Details(int id)
    {
        var vet = await _veterinarianService.GetByIdAsync(id);
        return vet is null ? NotFound() : View(vet);
    }

    public async Task<IActionResult> Create()
    {
        var model = new VeterinarianFormViewModel();
        await LoadOptionsAsync(model);
        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> Create(VeterinarianFormViewModel model)
    {
        if (model.CreateNewAccount)
            model.Veterinarian.UserId = null;

        PrepareSpecializations(model);

        if (ModelState.IsValid)
        {
            var result = await _veterinarianService.CreateAsync(
                model.Veterinarian, model.SelectedServiceIds, model.ToNewAccount());

            if (result.Succeeded)
            {
                Success($"{result.Data!.FullName} eklendi. Şimdi çalışma saatlerini tanımlayabilirsiniz.");
                return RedirectToAction(nameof(Details), new { id = result.Data.Id });
            }

            if (ToHttpFailure(result) is { } failure)
                return failure;

            AddErrors(result);
        }

        await LoadOptionsAsync(model);
        return View(model);
    }

    public async Task<IActionResult> Edit(int id)
    {
        var vet = await _veterinarianService.GetByIdAsync(id);
        if (vet is null)
            return NotFound();

        var model = new VeterinarianFormViewModel
        {
            Veterinarian = vet,
            SelectedServiceIds = vet.ServiceItems.Select(s => s.Id).ToList()
        };
        model.LoadSpecializations();
        await LoadOptionsAsync(model);
        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, VeterinarianFormViewModel model)
    {
        if (id != model.Veterinarian.Id)
            return BadRequest();

        if (model.CreateNewAccount)
            model.Veterinarian.UserId = null;

        PrepareSpecializations(model);

        if (ModelState.IsValid)
        {
            var result = await _veterinarianService.UpdateAsync(
                model.Veterinarian, model.SelectedServiceIds, model.ToNewAccount());

            if (result.Succeeded)
            {
                Success("Veteriner bilgileri güncellendi.");
                return RedirectToAction(nameof(Details), new { id });
            }

            if (ToHttpFailure(result) is { } failure)
                return failure;

            AddErrors(result);
        }

        await LoadOptionsAsync(model);
        return View(model);
    }

    public async Task<IActionResult> Delete(int id)
    {
        var vet = await _veterinarianService.GetByIdAsync(id);
        return vet is null ? NotFound() : View(vet);
    }

    [HttpPost, ActionName("Delete")]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var result = await _veterinarianService.DeleteAsync(id);
        if (result.Succeeded)
        {
            Success("Veteriner kaydı silindi.");
            return RedirectToAction(nameof(Index));
        }

        if (ToHttpFailure(result) is { } failure)
            return failure;

        Error(result.ErrorMessage);
        return RedirectToAction(nameof(Delete), new { id });
    }

    /// <summary>
    /// Uzmanlık alanı formda checkbox listesi olarak gelir; entity'deki tek metin alanı buradan doldurulur.
    /// Bu alan formdan doğrudan bağlanmadığı için onun "zorunlu" hatası kaldırılır; boş seçim ve uzunluk
    /// hatası işaretleme listesinin altında gösterilmek üzere SelectedSpecializations alanına yazılır.
    /// </summary>
    private void PrepareSpecializations(VeterinarianFormViewModel model)
    {
        var error = model.ApplySpecializations();
        ModelState.Remove("Veterinarian.Specialization");
        if (error is not null)
            ModelState.AddModelError(nameof(VeterinarianFormViewModel.SelectedSpecializations), error);
    }

    private async Task LoadOptionsAsync(VeterinarianFormViewModel model)
    {
        var vetId = model.Veterinarian.Id == 0 ? (int?)null : model.Veterinarian.Id;

        model.ClinicOptions = new SelectList(await _clinicService.GetAllAsync(), "Id", "Name", model.Veterinarian.ClinicId);
        model.UserAccountOptions = new SelectList(
            await _veterinarianService.GetLinkableUserAccountsAsync(vetId), "Id", "Label", model.Veterinarian.UserId);
        model.AllServices = await _serviceItemService.GetAllAsync();
    }
}
