namespace VeterinerKlinikSistemi.DTOs;

/// <summary>Sistem geneli randevu ve hasta istatistikleri (yalnızca Admin).</summary>
public record StatisticsDto
{
    public DateTime GeneratedAt { get; init; }

    public int ClinicCount { get; init; }
    public int ActiveVeterinarianCount { get; init; }
    public int ActiveServiceCount { get; init; }

    /// <summary>Kayıtlı hayvan (hasta) sayısı.</summary>
    public int PetCount { get; init; }

    /// <summary>En az bir hayvanı olan farklı sahip sayısı.</summary>
    public int PetOwnerCount { get; init; }

    public int TotalAppointmentCount { get; init; }
    public int TodayAppointmentCount { get; init; }

    /// <summary>Saati gelmemiş, beklemede veya onaylanmış randevular.</summary>
    public int UpcomingAppointmentCount { get; init; }

    public int ThisMonthAppointmentCount { get; init; }

    /// <summary>Onay bekleyen (Beklemede durumundaki, saati gelmemiş) randevular.</summary>
    public int PendingAppointmentCount { get; init; }

    /// <summary>Toplam aşı kaydı sayısı.</summary>
    public int VaccineRecordCount { get; init; }

    /// <summary>Tamamlanan randevuların hizmet ücretleri toplamı (₺).</summary>
    public decimal CompletedRevenue { get; init; }

    public List<CountItemDto> AppointmentsByStatus { get; init; } = [];
    public List<CountItemDto> PetsBySpecies { get; init; } = [];
    public List<CountItemDto> TopServices { get; init; } = [];
    public List<CountItemDto> TopVeterinarians { get; init; } = [];
}

/// <summary>Gruplanmış sayım satırı (ör. "Kedi": 12).</summary>
public record CountItemDto(string Name, int Count);

/// <summary>Hizmet türüne göre randevu sayısı ve ciro raporu satırı.</summary>
public record ServiceReportItemDto(
    int ServiceItemId,
    string ServiceName,
    int AppointmentCount,
    int CompletedCount,
    int CancelledCount,
    decimal Revenue);
