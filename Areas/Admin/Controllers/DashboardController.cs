using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinikSistemi.Areas.Admin.Models;
using VeterinerKlinikSistemi.DTOs;
using VeterinerKlinikSistemi.Models;
using VeterinerKlinikSistemi.Services;

namespace VeterinerKlinikSistemi.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = AppRoles.Admin)]
public class DashboardController : AdminControllerBase
{
    private readonly IClinicService _clinicService;
    private readonly IServiceItemService _serviceItemService;
    private readonly IVeterinarianService _veterinarianService;
    private readonly IAppointmentService _appointmentService;
    private readonly IStatisticsService _statisticsService;

    public DashboardController(
        IClinicService clinicService,
        IServiceItemService serviceItemService,
        IVeterinarianService veterinarianService,
        IAppointmentService appointmentService,
        IStatisticsService statisticsService)
    {
        _clinicService = clinicService;
        _serviceItemService = serviceItemService;
        _veterinarianService = veterinarianService;
        _appointmentService = appointmentService;
        _statisticsService = statisticsService;
    }

    public async Task<IActionResult> Index()
    {
        var today = DateTime.Today;
        var clinics = await _clinicService.GetAllAsync();
        var services = await _serviceItemService.GetAllAsync();
        var vets = await _veterinarianService.GetAllAsync();
        var availabilities = await _veterinarianService.GetAllAvailabilitiesAsync();
        var todays = await _appointmentService.GetAppointmentsAsync(
            new AppointmentFilter { From = today, To = today.AddDays(1) });

        // Randevu, hayvan ve aşı sayıları istatistik servisinden (LINQ Count) alınır.
        var stats = (await _statisticsService.GetSummaryAsync()).Data;

        var model = new DashboardViewModel
        {
            ClinicCount = clinics.Count,
            ActiveClinicCount = clinics.Count(c => c.IsActive),
            ServiceCount = services.Count,
            ActiveServiceCount = services.Count(s => s.IsActive),
            VeterinarianCount = vets.Count,
            ActiveVeterinarianCount = vets.Count(v => v.IsActive),
            AvailabilityCount = availabilities.Count,
            VeterinariansWithoutSchedule = vets
                .Where(v => v.IsActive && availabilities.All(a => a.VeterinarianId != v.Id))
                .Select(v => v.FullName).ToList(),
            VeterinariansWithoutService = vets
                .Where(v => v.IsActive && v.ServiceItems.Count == 0)
                .Select(v => v.FullName).ToList(),
            TodaysAppointments = todays,
            TotalAppointmentCount = stats?.TotalAppointmentCount ?? 0,
            PendingAppointmentCount = stats?.PendingAppointmentCount ?? 0,
            PetCount = stats?.PetCount ?? 0,
            PetOwnerCount = stats?.PetOwnerCount ?? 0,
            VaccineRecordCount = stats?.VaccineRecordCount ?? 0
        };

        return View(model);
    }
}
