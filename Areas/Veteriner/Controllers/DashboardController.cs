using Microsoft.AspNetCore.Mvc;
using VeterinerKlinikSistemi.Services;

namespace VeterinerKlinikSistemi.Areas.Veteriner.Controllers;

/// <summary>Veteriner paneli ana sayfası: bugünkü randevular, onay bekleyenler ve yapılacaklar.</summary>
public class DashboardController : VetPanelControllerBase
{
    private readonly IAppointmentService _appointmentService;

    public DashboardController(IAppointmentService appointmentService)
    {
        _appointmentService = appointmentService;
    }

    public async Task<IActionResult> Index()
    {
        var result = await _appointmentService.GetMyVetDashboardAsync();
        if (!result.Succeeded)
            return ToHttpFailure(result) ?? BadRequest();

        return View(result.Data);
    }
}
