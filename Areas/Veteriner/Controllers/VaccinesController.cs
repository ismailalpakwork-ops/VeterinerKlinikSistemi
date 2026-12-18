using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VeterinerKlinikSistemi.Models.Entities;
using VeterinerKlinikSistemi.Models.ViewModels;
using VeterinerKlinikSistemi.Services;

namespace VeterinerKlinikSistemi.Areas.Veteriner.Controllers;

/// <summary>
/// Hekimin aşı kaydı yönetimi. Kapsam IVaccineService'te belirlenir: hekim yalnızca kendi kliniğinde
/// randevusu olan hastalara kayıt ekleyebilir ve yalnızca kendi uyguladığı kayıtları düzenleyip silebilir.
/// Kapsam dışı bir Id URL'den denenirse servis NotFound döner (404).
/// </summary>
public class VaccinesController : VetPanelControllerBase
{
    // "Uygulayan veteriner" formdan alınmaz; servis her zaman giriş yapan hekimi yazar.
    private const string FormFields = "PetId,VaccineName,AppliedDate,NextDueDate,Notes";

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
        if (!records.Succeeded)
            return ToHttpFailure(records) ?? BadRequest();

        var pets = await _vaccineService.GetManageablePetsAsync();
        return View(new VaccineRecordListViewModel
        {
            Records = records.Data!,
            Pets = pets.Data ?? [],
            PetId = petId,
            MyVeterinarianId = await _veterinarianService.GetCurrentVeterinarianIdAsync()
        });
    }

    [HttpGet]
    public async Task<IActionResult> Create(int? petId)
    {
        var model = new VaccineRecordFormViewModel
        {
            Record = new VaccineRecord { PetId = petId ?? 0, AppliedDate = DateOnly.FromDateTime(DateTime.Today) }
        };
        return await FormViewAsync(model);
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

        return await FormViewAsync(new VaccineRecordFormViewModel { Record = record });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var result = await _vaccineService.GetEditableByIdAsync(id);
        if (!result.Succeeded)
            return ToHttpFailure(result) ?? BadRequest();

        return await FormViewAsync(new VaccineRecordFormViewModel { Record = result.Data! });
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, [Bind(FormFields, Prefix = "Record")] VaccineRecord record)
    {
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
        return await FormViewAsync(new VaccineRecordFormViewModel { Record = record });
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

    private async Task<IActionResult> FormViewAsync(VaccineRecordFormViewModel model)
    {
        var pets = await _vaccineService.GetManageablePetsAsync();
        if (!pets.Succeeded)
            return ToHttpFailure(pets) ?? BadRequest();

        model.PetOptions = pets.Data!.Select(p => new SelectListItem(
            $"{p.Name} ({p.Species}) — {p.Owner?.FullName}", p.Id.ToString(), p.Id == model.Record.PetId));

        if (model.IsEdit && model.Record.Pet is { } pet)
            model.PetDisplayName = $"{pet.Name} ({pet.Species}) — {pet.Owner?.FullName}";

        var me = await _veterinarianService.GetCurrentVeterinarianAsync();
        model.FixedVeterinarianName = me?.FullName ?? "—";
        return View(model);
    }

    private void AddErrors(ServiceResult result)
    {
        foreach (var error in result.Errors)
            ModelState.AddModelError(string.Empty, error);
    }
}
