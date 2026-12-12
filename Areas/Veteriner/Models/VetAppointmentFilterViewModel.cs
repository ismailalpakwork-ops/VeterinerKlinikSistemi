using System.ComponentModel.DataAnnotations;
using VeterinerKlinikSistemi.DTOs;
using VeterinerKlinikSistemi.Models.Entities;

namespace VeterinerKlinikSistemi.Areas.Veteriner.Models;

/// <summary>Veteriner randevu listesindeki tarih/durum filtresi (GET parametreleri).</summary>
public class VetAppointmentFilterViewModel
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

    /// <summary>Form değerlerini Service katmanının filtresine çevirir (Bitiş günü dahil).</summary>
    public AppointmentFilter ToServiceFilter()
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var filter = new AppointmentFilter { Status = Status };

        switch (Period)
        {
            case "today":
                From = To = today;
                break;
            case "week":
                // Pazartesi-Pazar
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

public class VetAppointmentListViewModel
{
    public VetAppointmentFilterViewModel Filter { get; init; } = new();
    public List<Appointment> Appointments { get; init; } = [];
}

/// <summary>Muayene formu: gösterim için randevu + gönderilen form alanları.</summary>
public class ExaminationFormViewModel
{
    public Appointment? Appointment { get; set; }
    public ExaminationDto Form { get; set; } = new();
}
