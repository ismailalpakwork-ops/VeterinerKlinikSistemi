using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VeterinerKlinikSistemi.Models.Entities;
using VeterinerKlinikSistemi.Models.ViewModels;
using VeterinerKlinikSistemi.Services;

namespace VeterinerKlinikSistemi.Areas.Admin.Controllers;

/// <summary>
/// Admin: tüm hayvanların aşı kayıtlarını listeleme, ekleme, düzenleme ve silme.
/// İş kuralları (tarih kontrolü, kapsam, uygulayan veteriner) IVaccineService içindedir.
/// </summary>
public class VaccinesController : AdminControllerBase
{
    // Formdan yalnızca bu alanlar bağlanır (mass assignment engeli).
    private const string FormFields = "PetId,VaccineName,AppliedDate,NextDueDate,VeterinarianId,Notes";

    private readonly IVaccineService _vaccineService;
    private readonly IVeterinarianService _veterinarianService;

    public VaccinesController(IVaccineService vaccineService, IVeterinarianService veterinarianService)
    {
        _vaccineService = vaccineService;
        _veterinarianService = veterinarianService;
    }

    public async Task<IActionResult> Index(int? petId)
    {
        var records = await _vaccineService.GetManageableRecordsAsync(petId);
        var pets = await _vaccineService.GetManageablePetsAsync();
        if (!records.Succeeded)
            return ToHttpFailure(records) ?? BadRequest();

        return View(new VaccineRecordListViewModel
        {
            Records = records.Data!,
            Pets = pets.Data ?? [],
            PetId = petId,
            IsAdmin = true
        });
    }

    [HttpGet]
    public async Task<IActionResult> Create(int? petId)
    {
        var model = new VaccineRecordFormViewModel
        {
            Record = new VaccineRecord { PetId = petId ?? 0, AppliedDate = DateOnly.FromDateTime(DateTime.Today) }
        };
        await LoadOptionsAsync(model);
        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> Create([Bind(FormFields, Prefix = "Record")] VaccineRecord record)
    {
        if (ModelState.IsValid)
        {
            var result = await _vaccineService.AddAsync(record);
            if (result.Succeeded)
            {
                Success($"{result.Data!.VaccineName} aşı kaydı eklendi.");
                return RedirectToAction(nameof(Index), new { petId = result.Data.PetId });
            }

            if (ToHttpFailure(result) is { } failure)
                return failure;

            AddErrors(result);
        }

        var model = new VaccineRecordFormViewModel { Record = record };
        await LoadOptionsAsync(model);
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var result = await _vaccineService.GetEditableByIdAsync(id);
        if (!result.Succeeded)
            return ToHttpFailure(result) ?? BadRequest();

        var model = new VaccineRecordFormViewModel { Record = result.Data! };
        await LoadOptionsAsync(model);
        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, [Bind(FormFields, Prefix = "Record")] VaccineRecord record)
    {
        // Güncellenecek kayıt her zaman rotadaki Id'dir; hayvan değiştirilemez (servis PetId'yi mevcut kayıttan alır).
        record.Id = id;
        ModelState.Remove("Record.PetId");

        if (ModelState.IsValid)
        {
            var result = await _vaccineService.UpdateAsync(record);
            if (result.Succeeded)
            {
                Success("Aşı kaydı güncellendi.");
                return RedirectToAction(nameof(Index));
            }

            if (ToHttpFailure(result) is { } failure)
                return failure;

            AddErrors(result);
        }

        var existing = await _vaccineService.GetEditableByIdAsync(id);
        if (!existing.Succeeded)
            return ToHttpFailure(existing) ?? BadRequest();

        record.PetId = existing.Data!.PetId;
        record.Pet = existing.Data.Pet;
        var model = new VaccineRecordFormViewModel { Record = record };
        await LoadOptionsAsync(model);
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _vaccineService.GetEditableByIdAsync(id);
        return result.Succeeded ? View(result.Data) : ToHttpFailure(result) ?? BadRequest();
    }

    [HttpPost, ActionName("Delete")]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var result = await _vaccineService.DeleteAsync(id);
        if (result.Succeeded)
        {
            Success("Aşı kaydı silindi.");
            return RedirectToAction(nameof(Index));
        }

        if (ToHttpFailure(result) is { } failure)
            return failure;

        Error(result.ErrorMessage);
        return RedirectToAction(nameof(Index));
    }

    private async Task LoadOptionsAsync(VaccineRecordFormViewModel model)
    {
        var pets = await _vaccineService.GetManageablePetsAsync();
        model.PetOptions = (pets.Data ?? []).Select(p => new SelectListItem(
            $"{p.Name} ({p.Species}) — {p.Owner?.FullName}", p.Id.ToString(), p.Id == model.Record.PetId));

        if (model.IsEdit && model.Record.Pet is { } pet)
            model.PetDisplayName = $"{pet.Name} ({pet.Species}) — {pet.Owner?.FullName}";

        model.VeterinarianOptions = new SelectList(
            await _veterinarianService.GetAllAsync(), "Id", "FullName", model.Record.VeterinarianId);
    }
}
