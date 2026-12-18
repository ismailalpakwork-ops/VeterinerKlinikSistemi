using VeterinerKlinikSistemi.Models.Entities;

namespace VeterinerKlinikSistemi.Areas.Admin.Models;

public class DashboardViewModel
{
    public int ClinicCount { get; init; }
    public int ActiveClinicCount { get; init; }
    public int ServiceCount { get; init; }
    public int ActiveServiceCount { get; init; }
    public int VeterinarianCount { get; init; }
    public int ActiveVeterinarianCount { get; init; }
    public int AvailabilityCount { get; init; }

    /// <summary>Aktif ama hiç çalışma saati tanımlanmamış (randevu alınamayan) veterinerler.</summary>
    public List<string> VeterinariansWithoutSchedule { get; init; } = [];

    /// <summary>Aktif ama hiç hizmet atanmamış (randevu alınamayan) veterinerler.</summary>
    public List<string> VeterinariansWithoutService { get; init; } = [];

    public List<Appointment> TodaysAppointments { get; init; } = [];

    // ------------------------------------------------ IStatisticsService'ten gelen sayılar
    public int TotalAppointmentCount { get; init; }
    public int PendingAppointmentCount { get; init; }
    public int PetCount { get; init; }
    public int PetOwnerCount { get; init; }
    public int VaccineRecordCount { get; init; }
}
