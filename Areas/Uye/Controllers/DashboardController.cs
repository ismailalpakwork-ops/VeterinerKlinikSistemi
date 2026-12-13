using Microsoft.AspNetCore.Mvc;
using VeterinerKlinikSistemi.Areas.Uye.Models;
using VeterinerKlinikSistemi.Services;

namespace VeterinerKlinikSistemi.Areas.Uye.Controllers;

/// <summary>Üye paneli ana sayfası: hayvanlar, yaklaşan randevular, yaklaşan aşılar ve son muayeneler.</summary>
public class DashboardController : MemberPanelControllerBase
{
    private readonly IAppointmentService _appointmentService;
    private readonly IPetService _petService;
    private readonly IVaccineService _vaccineService;

    public DashboardController(IAppointmentService appointmentService, IPetService petService, IVaccineService vaccineService)
    {
        _appointmentService = appointmentService;
        _petService = petService;
        _vaccineService = vaccineService;
    }

    public async Task<IActionResult> Index()
    {
        var schedule = await _vaccineService.GetMyScheduleAsync(daysAhead: 30);

        return View(new MemberDashboardViewModel
        {
            Summary = await _appointmentService.GetOwnerDashboardAsync(),
            Pets = await _petService.GetMyPetsAsync(),
            VaccineSchedule = schedule.Data ?? []
        });
    }
}
