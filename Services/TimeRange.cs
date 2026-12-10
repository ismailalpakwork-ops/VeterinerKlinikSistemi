namespace VeterinerKlinikSistemi.Services;

/// <summary>
/// Projedeki tek çakışma kuralı:
///     NewStart &lt; ExistingEnd  &amp;&amp;  NewEnd &gt; ExistingStart
/// Bitişi 10:30 olan bir randevunun hemen ardından 10:30'da yeni randevu başlayabilir
/// (uçların değmesi çakışma sayılmaz). Veritabanı sorgularında aynı ifade LINQ içinde
/// yazılır; bu sınıf bellekteki hesaplar (müsait saat listesi, mesai aralıkları) içindir.
/// </summary>
public static class TimeRange
{
    public static bool Overlaps(DateTime newStart, DateTime newEnd, DateTime existingStart, DateTime existingEnd)
        => newStart < existingEnd && newEnd > existingStart;

    public static bool Overlaps(TimeOnly newStart, TimeOnly newEnd, TimeOnly existingStart, TimeOnly existingEnd)
        => newStart < existingEnd && newEnd > existingStart;
}

/// <summary>Bir günün içindeki çalışma aralığı (ör. 09:00-17:00).</summary>
public readonly record struct TimeWindow(TimeOnly Start, TimeOnly End);
