using Microsoft.AspNetCore.Mvc;
using VeterinerKlinikSistemi.Areas.Uye.Models;
using VeterinerKlinikSistemi.DTOs;
using VeterinerKlinikSistemi.Services;

namespace VeterinerKlinikSistemi.Areas.Uye.Controllers;

/// <summary>
/// "Randevularım": kendi hayvanları için randevu alma, listeleme, detay (muayene özeti) ve iptal.
/// Müsait saatler ve çakışma kontrolü Service katmanında hesaplanır; bu controller yalnızca
/// formu ve AJAX uç noktalarını sağlar.
/// </summary>
public class AppointmentsController : MemberPanelControllerBase
{
    private readonly IAppointmentService _appointmentService;
    private readonly IPetService _petService;
    private readonly IServiceItemService _serviceItemService;
    private readonly IVeterinarianService _veterinarianService;

    public AppointmentsController(
        IAppointmentService appointmentService,
        IPetService petService,
        IServiceItemService serviceItemService,
        IVeterinarianService veterinarianService)
    {
        _appointmentService = appointmentService;
        _petService = petService;
        _serviceItemService = serviceItemService;
        _veterinarianService = veterinarianService;
    }

    // GET /Uye/Appointments?Period=upcoming&Status=1&PetId=3
    public async Task<IActionResult> Index([FromQuery] OwnerAppointmentFilterViewModel filter)
    {
        if (string.IsNullOrEmpty(filter.Period))
            filter.Period = "upcoming";

        var appointments = await _appointmentService.GetOwnerAppointmentsAsync(filter.ToServiceFilter());

        // Yaklaşan randevular en yakından, diğerleri en yeniden başlayarak gösterilir.
        if (filter.Period == "upcoming")
            appointments.Reverse();

        return View(new OwnerAppointmentListViewModel
        {
            Filter = filter,
            Pets = await _petService.GetMyPetsAsync(),
            Appointments = appointments
        });
    }

    // GET /Uye/Appointments/Details/5 — başkasının randevusu ise 404.
    public async Task<IActionResult> Details(int id)
    {
        var result = await _appointmentService.GetOwnerAppointmentByIdAsync(id);
        if (!result.Succeeded)
            return ToHttpFailure(result) ?? BadRequest();

        return View(result.Data);
    }

    // ---------------------------------------------------------------- Randevu alma

    [HttpGet]
    public async Task<IActionResult> Create(int? petId)
    {
        var model = new AppointmentBookingViewModel
        {
            Date = DateOnly.FromDateTime(DateTime.Today.AddDays(1))
        };

        // Hayvan detayından gelindiyse ön seçim yapılır (başkasının hayvanı ise listede olmadığı için yok sayılır).
        if (petId is not null)
            model.Form.PetId = petId.Value;

        await FillListsAsync(model);
        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> Create([Bind(Prefix = nameof(AppointmentBookingViewModel.Form))] AppointmentCreateDto form, DateOnly? date)
    {
        if (ModelState.IsValid)
        {
            var result = await _appointmentService.CreateOwnerAppointmentAsync(form);
            if (result.Succeeded)
            {
                var a = result.Data!;
                Success($"{a.Pet?.Name} için {a.StartTime:dd.MM.yyyy HH:mm} randevu talebiniz alındı. Veteriner onayı bekleniyor.");
                return RedirectToAction(nameof(Details), new { id = a.Id });
            }

            if (ToHttpFailure(result) is { } failure)
                return failure;

            AddErrors(result);
        }

        var model = new AppointmentBookingViewModel
        {
            Form = form,
            Date = date ?? (form.StartTime is { } start ? DateOnly.FromDateTime(start) : null)
        };
        await FillListsAsync(model);
        return View(model);
    }

    // GET /Uye/Appointments/Veterinarians?serviceItemId=2 (AJAX)
    [HttpGet]
    public async Task<IActionResult> Veterinarians(int serviceItemId)
    {
        var vets = await _veterinarianService.GetBookableForServiceAsync(serviceItemId);
        return Json(vets.Select(v => new
        {
            id = v.Id,
            name = v.FullName,
            specialization = v.Specialization,
            clinic = v.Clinic?.Name
        }));
    }

    // GET /Uye/Appointments/Slots?veterinarianId=1&serviceItemId=2&date=2026-12-14 (AJAX)
    [HttpGet]
    public async Task<IActionResult> Slots(int veterinarianId, int serviceItemId, DateOnly date)
    {
        var result = await _appointmentService.GetAvailableSlotsAsync(veterinarianId, serviceItemId, date);
        if (!result.Succeeded)
        {
            var body = new { message = result.ErrorMessage };
            return result.ErrorType == ServiceErrorType.NotFound ? NotFound(body) : BadRequest(body);
        }

        return Json(result.Data!.Select(s => new
        {
            start = s.Start.ToString("yyyy-MM-dd'T'HH:mm"),
            label = s.Label
        }));
    }

    // ---------------------------------------------------------------- İptal

    [HttpPost]
    public async Task<IActionResult> Cancel(int id, string? reason, string? returnUrl)
    {
        var result = await _appointmentService.CancelOwnerAppointmentAsync(id, reason);
        if (result.Succeeded)
            Success("Randevunuz iptal edildi.");
        else if (ToHttpFailure(result) is { } failure)
            return failure;
        else
            Error(result.ErrorMessage);

        // Açık yönlendirmeye karşı yalnızca site içi adrese dönülür.
        return !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)
            ? LocalRedirect(returnUrl)
            : RedirectToAction(nameof(Details), new { id });
    }

    // ---------------------------------------------------------------- Yardımcı

    private async Task FillListsAsync(AppointmentBookingViewModel model)
    {
        model.Pets = await _petService.GetMyPetsAsync();
        model.Services = await _serviceItemService.GetAllAsync(onlyActive: true);
    }
}
