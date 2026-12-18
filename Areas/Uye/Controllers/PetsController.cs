using Microsoft.AspNetCore.Mvc;
using VeterinerKlinikSistemi.Areas.Uye.Models;
using VeterinerKlinikSistemi.DTOs;
using VeterinerKlinikSistemi.Models.Entities;
using VeterinerKlinikSistemi.Services;

namespace VeterinerKlinikSistemi.Areas.Uye.Controllers;

/// <summary>
/// "Hayvanlarım": kullanıcının kendi evcil hayvanlarını listeleme, ekleme, düzenleme, onaylı silme
/// ve detay (aşı kayıtları, aşı takvimi, randevu/muayene geçmişi). Sahip bilgisi formdan alınmaz.
/// Aşı kayıtları burada salt okunurdur; ekleme/düzenleme veteriner ve yönetici panelindedir.
/// </summary>
public class PetsController : MemberPanelControllerBase
{
    // Formdan yalnızca bu alanlar bağlanır; OwnerId, CreatedAt gibi alanlar dışarıdan atanamaz.
    private const string PetFormFields = "Name,Species,Breed,Gender,BirthDate,WeightKg,Notes";

    private readonly IPetService _petService;
    private readonly IVaccineService _vaccineService;
    private readonly IAppointmentService _appointmentService;

    public PetsController(IPetService petService, IVaccineService vaccineService, IAppointmentService appointmentService)
    {
        _petService = petService;
        _vaccineService = vaccineService;
        _appointmentService = appointmentService;
    }

    public async Task<IActionResult> Index() => View(await _petService.GetMyPetsAsync());

    // GET /Uye/Pets/Details/5 — başkasının hayvanı ise 404.
    public async Task<IActionResult> Details(int id)
    {
        var pet = await _petService.GetMyPetByIdAsync(id);
        if (!pet.Succeeded)
            return ToHttpFailure(pet) ?? BadRequest();

        var schedule = await _vaccineService.GetMyScheduleAsync(id, daysAhead: 365);

        return View(new PetDetailsViewModel
        {
            Pet = pet.Data!,
            VaccineSchedule = schedule.Data ?? [],
            Appointments = await _appointmentService.GetOwnerAppointmentsAsync(new AppointmentFilter { PetId = id })
        });
    }

    [HttpGet]
    public IActionResult Create() => View(new Pet());

    [HttpPost]
    public async Task<IActionResult> Create([Bind(PetFormFields)] Pet pet)
    {
        if (!ModelState.IsValid)
            return View(pet);

        var result = await _petService.CreateMyPetAsync(pet);
        if (result.Succeeded)
        {
            Success($"{result.Data!.Name} hayvanlarınıza eklendi.");
            return RedirectToAction(nameof(Details), new { id = result.Data.Id });
        }

        if (ToHttpFailure(result) is { } failure)
            return failure;

        AddErrors(result);
        return View(pet);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var result = await _petService.GetMyPetByIdAsync(id);
        if (!result.Succeeded)
            return ToHttpFailure(result) ?? BadRequest();

        return View(result.Data);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, [Bind(PetFormFields)] Pet pet)
    {
        // Güncellenecek kayıt her zaman rotadaki Id'dir; servis bu Id'nin kullanıcıya ait olduğunu doğrular.
        pet.Id = id;

        if (!ModelState.IsValid)
            return View(pet);

        var result = await _petService.UpdateMyPetAsync(pet);
        if (result.Succeeded)
        {
            Success("Hayvan bilgileri güncellendi.");
            return RedirectToAction(nameof(Details), new { id });
        }

        if (ToHttpFailure(result) is { } failure)
            return failure;

        AddErrors(result);
        return View(pet);
    }

    // GET /Uye/Pets/Delete/5 — onay ekranı; başkasının hayvanı ise 404.
    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _petService.GetMyPetDeletionSummaryAsync(id);
        if (!result.Succeeded)
            return ToHttpFailure(result) ?? BadRequest();

        return View(result.Data);
    }

    [HttpPost, ActionName("Delete")]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var result = await _petService.DeleteMyPetAsync(id);
        if (result.Succeeded)
        {
            Success("Hayvan kaydı ve bağlı tüm randevu/aşı kayıtları silindi.");
            return RedirectToAction(nameof(Index));
        }

        if (ToHttpFailure(result) is { } failure)
            return failure;

        Error(result.ErrorMessage);
        return RedirectToAction(nameof(Delete), new { id });
    }
}
