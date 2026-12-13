using VeterinerKlinikSistemi.Models.Entities;

namespace VeterinerKlinikSistemi.DTOs;

/// <summary>Üye panelinin özet ekranı. Tüm sayılar yalnızca giriş yapan kullanıcının kendi hayvanlarından hesaplanır.</summary>
public class OwnerDashboardDto
{
    public int PetCount { get; init; }
    public int PendingCount { get; init; }
    public int UpcomingConfirmedCount { get; init; }
    public int CompletedCount { get; init; }

    /// <summary>Saati gelmemiş, bekleyen veya onaylanmış en yakın randevular.</summary>
    public List<Appointment> UpcomingAppointments { get; init; } = [];

    /// <summary>Teşhis girilmiş son tamamlanan randevular (muayene özeti).</summary>
    public List<Appointment> RecentExaminations { get; init; } = [];
}
