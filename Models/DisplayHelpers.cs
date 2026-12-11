using System.ComponentModel.DataAnnotations;
using System.Reflection;

namespace VeterinerKlinikSistemi.Models;

/// <summary>Görünümlerde gün ve enum adlarını Türkçe göstermek için yardımcılar.</summary>
public static class DisplayHelpers
{
    /// <summary>Haftanın günleri Pazartesi'den başlayarak (Türkiye'deki kullanım).</summary>
    public static readonly DayOfWeek[] WeekDays =
    {
        DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday,
        DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday
    };

    public static string ToTurkish(this DayOfWeek day) => day switch
    {
        DayOfWeek.Monday => "Pazartesi",
        DayOfWeek.Tuesday => "Salı",
        DayOfWeek.Wednesday => "Çarşamba",
        DayOfWeek.Thursday => "Perşembe",
        DayOfWeek.Friday => "Cuma",
        DayOfWeek.Saturday => "Cumartesi",
        DayOfWeek.Sunday => "Pazar",
        _ => day.ToString()
    };

    /// <summary>Pazartesi = 0 ... Pazar = 6 (listeleri hafta sırasına dizmek için).</summary>
    public static int WeekOrder(this DayOfWeek day) => ((int)day + 6) % 7;

    /// <summary>Enum değerinin [Display(Name = ...)] adı; yoksa kendi adı.</summary>
    public static string GetDisplayName(this Enum value) =>
        value.GetType().GetField(value.ToString())?.GetCustomAttribute<DisplayAttribute>()?.GetName()
        ?? value.ToString();
}
