using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using VeterinerKlinikSistemi.DTOs;
using VeterinerKlinikSistemi.Models.Entities;

namespace VeterinerKlinikSistemi.Areas.Admin.Models;

/// <summary>Admin randevu listesindeki filtre (GET parametreleri).</summary>
public class AdminAppointmentFilterViewModel
{
    /// <summary>Hazır aralık: today, week, upcoming, past, all. Boşsa From/To kullanılır.</summary>
    public string? Period { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Başlangıç")]
    public DateOnly? From { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Bitiş")]
    public DateOnly? To { get; set; }

    [Display(Name = "Durum")]
    public AppointmentStatus? Status { get; set; }

    [Display(Name = "Klinik")]
    public int? ClinicId { get; set; }

    [Display(Name = "Veteriner")]
    public int? VeterinarianId { get; set; }

    /// <summary>Form değerlerini Service katmanının filtresine çevirir (Bitiş günü dahil).</summary>
    public AppointmentFilter ToServiceFilter()
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var filter = new AppointmentFilter { Status = Status, ClinicId = ClinicId, VeterinarianId = VeterinarianId };

        switch (Period)
        {
            case "today":
                From = To = today;
                break;
            case "week":
                var monday = today.AddDays(-(((int)today.DayOfWeek + 6) % 7));
                From = monday;
                To = monday.AddDays(6);
                break;
            case "upcoming":
                filter.OnlyUpcoming = true;
                From = To = null;
                break;
            case "past":
                From = null;
                To = today.AddDays(-1);
                break;
            case "all":
                From = To = null;
                break;
        }

        if (From is { } from && To is { } to && to < from)
            (From, To) = (to, from);

        filter.From = From?.ToDateTime(TimeOnly.MinValue);
        filter.To = To?.AddDays(1).ToDateTime(TimeOnly.MinValue);
        return filter;
    }
}

public class AdminAppointmentListViewModel
{
    public AdminAppointmentFilterViewModel Filter { get; init; } = new();
    public List<Appointment> Appointments { get; init; } = [];
    public IEnumerable<SelectListItem> ClinicOptions { get; init; } = [];
    public IEnumerable<SelectListItem> VeterinarianOptions { get; init; } = [];
}

/// <summary>Admin randevu düzenleme formu: değiştirilemeyen bilgiler (hayvan, sahip) + düzenlenebilir alanlar.</summary>
public class AdminAppointmentEditViewModel
{
    public int Id { get; set; }

    public AppointmentUpdateDto Input { get; set; } = new();

    // Yalnızca gösterim için (formdan geri okunmaz).
    public Appointment? Current { get; set; }
    public IEnumerable<SelectListItem> VeterinarianOptions { get; set; } = [];
    public IEnumerable<SelectListItem> ServiceOptions { get; set; } = [];
}
