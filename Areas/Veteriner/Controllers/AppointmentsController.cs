using Microsoft.AspNetCore.Mvc;
using VeterinerKlinikSistemi.Areas.Veteriner.Models;
using VeterinerKlinikSistemi.DTOs;
using VeterinerKlinikSistemi.Models.Entities;
using VeterinerKlinikSistemi.Services;

namespace VeterinerKlinikSistemi.Areas.Veteriner.Controllers;

/// <summary>
/// Hekimin kendi randevuları: listeleme (tarih/durum filtresi), detay, onay, ret/iptal,
/// tamamlama ve muayene kaydı. Her işlem Id ile Service katmanına gider; servis randevunun
/// bu hekime ait olduğunu doğrular, değilse 404 döner (URL'den Id değiştirme / IDOR engeli).
/// </summary>
public class AppointmentsController : VetPanelControllerBase
{
    private readonly IAppointmentService _appointmentService;

    public AppointmentsController(IAppointmentService appointmentService)
    {
        _appointmentService = appointmentService;
    }

    // GET /Veteriner/Appointments?Period=today&Status=0
    public async Task<IActionResult> Index([FromQuery] VetAppointmentFilterViewModel filter)
    {
        // Filtre verilmeden açılırsa yaklaşan randevular gösterilir.
        if (Request.Query.Count == 0)
            filter.Period = "upcoming";

        var result = await _appointmentService.GetMyVetAppointmentsAsync(filter.ToServiceFilter());
        if (!result.Succeeded)
            return ToHttpFailure(result) ?? BadRequest();

        return View(new VetAppointmentListViewModel { Filter = filter, Appointments = result.Data! });
    }

    public async Task<IActionResult> Details(int id)
    {
        var result = await _appointmentService.GetMyVetAppointmentByIdAsync(id);
        if (!result.Succeeded)
            return ToHttpFailure(result) ?? BadRequest();

        return View(result.Data);
    }

    [HttpPost]
    public Task<IActionResult> Confirm(int id, string? returnUrl) =>
        RunAsync(() => _appointmentService.ConfirmAsync(id), "Randevu onaylandı.", id, returnUrl);

    [HttpPost]
    public Task<IActionResult> Reject(int id, string? reason, string? returnUrl) =>
        RunAsync(() => _appointmentService.RejectAsync(id, reason), "Randevu iptal edildi / reddedildi.", id, returnUrl);

    [HttpPost]
    public async Task<IActionResult> Complete(int id)
    {
        var result = await _appointmentService.CompleteAsync(id);
        if (result.Succeeded)
        {
            Success("Randevu tamamlandı. Şimdi muayene kaydını girebilirsiniz.");
            return RedirectToAction(nameof(Examination), new { id });
        }

        if (ToHttpFailure(result) is { } failure)
            return failure;

        Error(result.ErrorMessage);
        return RedirectToAction(nameof(Details), new { id });
    }

    // ---------------------------------------------------------------- Muayene kaydı

    [HttpGet]
    public async Task<IActionResult> Examination(int id)
    {
        var result = await _appointmentService.GetMyVetAppointmentByIdAsync(id);
        if (!result.Succeeded)
            return ToHttpFailure(result) ?? BadRequest();

        var appointment = result.Data!;
        if (appointment.Status != AppointmentStatus.Tamamlandi)
        {
            Error("Muayene kaydı yalnızca 'Tamamlandı' durumundaki randevulara girilebilir.");
            return RedirectToAction(nameof(Details), new { id });
        }

        return View(new ExaminationFormViewModel
        {
            Appointment = appointment,
            Form = new ExaminationDto
            {
                ExaminationNotes = appointment.ExaminationNotes,
                Diagnosis = appointment.Diagnosis,
                Treatment = appointment.Treatment
            }
        });
    }

    [HttpPost]
    public async Task<IActionResult> Examination(int id, [Bind(Prefix = nameof(ExaminationFormViewModel.Form))] ExaminationDto form)
    {
        if (ModelState.IsValid)
        {
            var result = await _appointmentService.SaveExaminationAsync(id, form);
            if (result.Succeeded)
            {
                Success("Muayene kaydı kaydedildi.");
                return RedirectToAction(nameof(Details), new { id });
            }

            if (ToHttpFailure(result) is { } failure)
                return failure;

            foreach (var error in result.Errors)
                ModelState.AddModelError(string.Empty, error);
        }

        // Formu yeniden göstermek için randevu yine hekimin kapsamından okunur.
        var appointment = await _appointmentService.GetMyVetAppointmentByIdAsync(id);
        if (!appointment.Succeeded)
            return ToHttpFailure(appointment) ?? BadRequest();

        return View(new ExaminationFormViewModel { Appointment = appointment.Data, Form = form });
    }

    // ---------------------------------------------------------------- Yardımcı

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
