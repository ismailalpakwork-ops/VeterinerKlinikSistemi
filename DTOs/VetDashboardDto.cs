using VeterinerKlinikSistemi.Models.Entities;

namespace VeterinerKlinikSistemi.DTOs;

/// <summary>Veteriner panelinin özet ekranı. Tüm sayılar yalnızca giriş yapan hekimin randevularından hesaplanır.</summary>
public class VetDashboardDto
{
    public required Veterinarian Veterinarian { get; init; }

    public int TodayCount { get; init; }
    public int PendingCount { get; init; }
    public int UpcomingConfirmedCount { get; init; }

    /// <summary>Saati geçmiş ama hâlâ "Onaylandı" durumunda olan (tamamlanmayı bekleyen) randevular.</summary>
    public int AwaitingCompletionCount { get; init; }

    /// <summary>Tamamlanmış ama muayene notu girilmemiş randevular.</summary>
    public int AwaitingExaminationCount { get; init; }

    public List<Appointment> TodayAppointments { get; init; } = [];
    public List<Appointment> PendingAppointments { get; init; } = [];
}
