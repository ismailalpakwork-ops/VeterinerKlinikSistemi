using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VeterinerKlinikSistemi.Areas.Admin.Models;
using VeterinerKlinikSistemi.DTOs;
using VeterinerKlinikSistemi.Models.Entities;
using VeterinerKlinikSistemi.Services;

namespace VeterinerKlinikSistemi.Areas.Admin.Controllers;

/// <summary>
/// Admin randevu yönetimi: tüm randevuları listeleme (durum/tarih/klinik/veteriner filtresi), detay,
/// onaylama, gerekçeli ret/iptal, tamamlama ve onaylı silme. Durum geçiş kuralları IAppointmentService'tedir.
/// </summary>
public class AppointmentsController : AdminControllerBase
{
    private readonly IAppointmentService _appointmentService;
    private readonly IClinicService _clinicService;
    private readonly IVeterinarianService _veterinarianService;
    private readonly IServiceItemService _serviceItemService;

    public AppointmentsController(
        IAppointmentService appointmentService,
        IClinicService clinicService,
        IVeterinarianService veterinarianService,
        IServiceItemService serviceItemService)
    {
        _appointmentService = appointmentService;
        _clinicService = clinicService;
        _veterinarianService = veterinarianService;
        _serviceItemService = serviceItemService;
    }

    // GET /Admin/Appointments?Period=week&Status=0&ClinicId=1
    public async Task<IActionResult> Index([FromQuery] AdminAppointmentFilterViewModel filter)
    {
        if (Request.Query.Count == 0)
            filter.Period = "upcoming";

        var appointments = await _appointmentService.GetAppointmentsAsync(filter.ToServiceFilter());

        return View(new AdminAppointmentListViewModel
        {
            Filter = filter,
            Appointments = appointments,
            ClinicOptions = new SelectList(await _clinicService.GetAllAsync(), "Id", "Name", filter.ClinicId),
            VeterinarianOptions = new SelectList(
                await _veterinarianService.GetAllAsync(filter.ClinicId), "Id", "FullName", filter.VeterinarianId)
        });
    }

    public async Task<IActionResult> Details(int id)
    {
        var result = await _appointmentService.GetByIdAsync(id);
        return result.Succeeded ? View(result.Data) : ToHttpFailure(result) ?? BadRequest();
    }

    // GET /Admin/Appointments/Edit/5
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var result = await _appointmentService.GetByIdAsync(id);
        if (!result.Succeeded)
            return ToHttpFailure(result) ?? BadRequest();

        var appointment = result.Data!;
        var model = new AdminAppointmentEditViewModel
        {
            Id = id,
            Input = new AppointmentUpdateDto
            {
                VeterinarianId = appointment.VeterinarianId,
                ServiceItemId = appointment.ServiceItemId,
                StartTime = appointment.StartTime,
                Notes = appointment.Notes
            }
        };
        return await EditViewAsync(model, appointment);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, AdminAppointmentEditViewModel model)
    {
        if (ModelState.IsValid)
        {
            var result = await _appointmentService.AdminUpdateAsync(id, model.Input);
            if (result.Succeeded)
            {
                Success("Randevu güncellendi. Veteriner veya saat değiştiyse randevu yeniden onay bekliyor.");
                return RedirectToAction(nameof(Details), new { id });
            }

            if (ToHttpFailure(result) is { } failure)
                return failure;
            AddErrors(result);
        }

        var current = await _appointmentService.GetByIdAsync(id);
        if (!current.Succeeded)
            return ToHttpFailure(current) ?? BadRequest();
        model.Id = id;
        return await EditViewAsync(model, current.Data!);
    }

    private async Task<IActionResult> EditViewAsync(AdminAppointmentEditViewModel model, Appointment current)
    {
        model.Current = current;
        model.VeterinarianOptions = new SelectList(
            await _veterinarianService.GetAllAsync(onlyActive: true), "Id", "FullName", model.Input.VeterinarianId);
        model.ServiceOptions = (await _serviceItemService.GetAllAsync(onlyActive: true))
            .Select(s => new SelectListItem(
                $"{s.Name} ({s.DurationMinutes} dk · {s.Price:N2} ₺)", s.Id.ToString(), s.Id == model.Input.ServiceItemId));
        return View(model);
    }

    [HttpPost]
    public Task<IActionResult> Confirm(int id, string? returnUrl) =>
        RunAsync(() => _appointmentService.AdminConfirmAsync(id), "Randevu onaylandı.", id, returnUrl);

    [HttpPost]
    public Task<IActionResult> Reject(int id, string? reason, string? returnUrl) =>
        RunAsync(() => _appointmentService.AdminRejectAsync(id, reason), "Randevu iptal edildi / reddedildi.", id, returnUrl);

    [HttpPost]
    public Task<IActionResult> Complete(int id, string? returnUrl) =>
        RunAsync(() => _appointmentService.AdminCompleteAsync(id), "Randevu tamamlandı olarak işaretlendi.", id, returnUrl);

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _appointmentService.GetByIdAsync(id);
        return result.Succeeded ? View(result.Data) : ToHttpFailure(result) ?? BadRequest();
    }

    [HttpPost, ActionName("Delete")]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var result = await _appointmentService.DeleteAsync(id);
        if (result.Succeeded)
        {
            Success($"Randevu #{id} kalıcı olarak silindi.");
            return RedirectToAction(nameof(Index));
        }

        if (ToHttpFailure(result) is { } failure)
            return failure;

        Error(result.ErrorMessage);
        return RedirectToAction(nameof(Details), new { id });
    }

    private async Task<IActionResult> RunAsync(Func<Task<ServiceResult>> action, string successMessage, int id, string? returnUrl)
    {
        var result = await action();
        if (result.Succeeded)
            Success(successMessage);
        else if (ToHttpFailure(result) is { } failure)
            return failure;
        else
            Error(result.ErrorMessage);

        // Açık yönlendirmeye karşı yalnızca site içi adrese dönülür.
        return !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)
            ? LocalRedirect(returnUrl)
            : RedirectToAction(nameof(Details), new { id });
    }
}
