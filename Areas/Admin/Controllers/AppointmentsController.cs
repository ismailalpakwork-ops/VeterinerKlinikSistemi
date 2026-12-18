using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VeterinerKlinikSistemi.Areas.Admin.Models;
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

    public AppointmentsController(
        IAppointmentService appointmentService,
        IClinicService clinicService,
        IVeterinarianService veterinarianService)
    {
        _appointmentService = appointmentService;
        _clinicService = clinicService;
        _veterinarianService = veterinarianService;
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
