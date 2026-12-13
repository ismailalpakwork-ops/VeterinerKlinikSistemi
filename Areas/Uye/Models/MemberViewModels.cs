using System.Globalization;
using System.ComponentModel.DataAnnotations;
using VeterinerKlinikSistemi.DTOs;
using VeterinerKlinikSistemi.Models.Entities;

namespace VeterinerKlinikSistemi.Areas.Uye.Models;

public class MemberDashboardViewModel
{
    public required OwnerDashboardDto Summary { get; init; }
    public List<Pet> Pets { get; init; } = [];
    public List<VaccineScheduleItemDto> VaccineSchedule { get; init; } = [];
}

public class PetDetailsViewModel
{
    public required Pet Pet { get; init; }
    public List<VaccineScheduleItemDto> VaccineSchedule { get; init; } = [];
    public List<Appointment> Appointments { get; init; } = [];
}

public class VaccineScheduleViewModel
{
    public int Days { get; init; }
    public int? PetId { get; init; }
    public IReadOnlyList<int> Ranges { get; init; } = [];
    public List<Pet> Pets { get; init; } = [];
    public List<VaccineScheduleItemDto> Items { get; init; } = [];
}

/// <summary>Randevu alma formu. Gönderilen veri yalnızca <see cref="Form"/> (DTO) ve tarih seçimidir.</summary>
public class AppointmentBookingViewModel
{
    public AppointmentCreateDto Form { get; set; } = new();

    /// <summary>Müsait saatlerin listeleneceği gün (yalnızca arayüz için; asıl değer Form.StartTime).</summary>
    [DataType(DataType.Date)]
    [Display(Name = "Tarih")]
    public DateOnly? Date { get; set; }

    public List<Pet> Pets { get; set; } = [];
    public List<ServiceItem> Services { get; set; } = [];
}

public class OwnerAppointmentListViewModel
{
    public required OwnerAppointmentFilterViewModel Filter { get; init; }
    public List<Pet> Pets { get; init; } = [];
    public List<Appointment> Appointments { get; init; } = [];
}

/// <summary>Randevularım listesindeki filtre (GET parametreleri).</summary>
public class OwnerAppointmentFilterViewModel
{
    /// <summary>upcoming, past veya all.</summary>
    public string? Period { get; set; }

    [Display(Name = "Durum")]
    public AppointmentStatus? Status { get; set; }

    [Display(Name = "Hayvan")]
    public int? PetId { get; set; }

    /// <summary>
    /// Service katmanının filtresine çevirir. PetId başka bir kullanıcının hayvanı olsa bile
    /// servis zaten yalnızca kullanıcının kendi randevularında arama yaptığı için sonuç boş döner.
    /// </summary>
    public AppointmentFilter ToServiceFilter()
    {
        var filter = new AppointmentFilter { Status = Status, PetId = PetId };
        switch (Period)
        {
            case "upcoming":
                filter.OnlyUpcoming = true;
                break;
            case "past":
                filter.To = DateTime.Now;
                break;
        }
        return filter;
    }
}

/// <summary>Görünümlerde kullanılan küçük yardımcılar (iş kuralının kendisi Service katmanındadır).</summary>
public static class MemberUiHelpers
{
    private static readonly CultureInfo Turkish = new("tr-TR");

    /// <summary>İptal butonunun gösterilip gösterilmeyeceği. Asıl kontrol CancelOwnerAppointmentAsync içinde yapılır.</summary>
    public static bool CanOwnerCancel(this Appointment a) =>
        (a.Status is AppointmentStatus.Beklemede or AppointmentStatus.Onaylandi) && a.StartTime > DateTime.Now;

    public static string? AgeText(this Pet pet)
    {
        if (pet.BirthDate is not { } birth)
            return null;

        var today = DateOnly.FromDateTime(DateTime.Today);
        var months = (today.Year - birth.Year) * 12 + today.Month - birth.Month - (today.Day < birth.Day ? 1 : 0);
        return months switch
        {
            < 1 => "1 aydan küçük",
            < 12 => $"{months} aylık",
            _ => months % 12 == 0 ? $"{months / 12} yaşında" : $"{months / 12} yaş {months % 12} ay"
        };
    }

    public static string SpeciesIcon(this Pet pet) => pet.Species.Trim().ToLower(Turkish) switch
    {
        var s when s.Contains("kedi") => "🐱",
        var s when s.Contains("köpek") => "🐶",
        var s when s.Contains("kuş") || s.Contains("muhabbet") || s.Contains("papağan") => "🐦",
        var s when s.Contains("tavşan") => "🐰",
        var s when s.Contains("balık") => "🐟",
        var s when s.Contains("hamster") || s.Contains("kemirgen") => "🐹",
        _ => "🐾"
    };
}
