namespace VeterinerKlinikSistemi.Models;

/// <summary>
/// Veteriner uzmanlık alanları. Veritabanında ayrı bir tablo açmak yerine mevcut
/// Veterinarian.Specialization metin alanında virgülle ayrılmış liste olarak saklanır
/// (ör. "Cerrahi, Dahiliye"). Arayüzde bu liste bölünerek rozet olarak gösterilir.
/// </summary>
public static class Specializations
{
    /// <summary>Veritabanındaki Specialization sütununun uzunluğu (nvarchar(300)); hazır alanların tamamı sığar.</summary>
    public const int MaxStoredLength = 300;

    public const string Separator = ", ";

    /// <summary>Admin formunda işaretlenebilen hazır uzmanlık alanları.</summary>
    public static readonly IReadOnlyList<string> Options =
    [
        "Genel Muayene",
        "Cerrahi",
        "Dahiliye",
        "Diş Hekimliği",
        "Aşılama",
        "Dermatoloji",
        "Göz Hastalıkları",
        "Doğum ve Jinekoloji",
        "Küçük Hayvan",
        "Egzotik Hayvan"
    ];

    /// <summary>Saklanan metni alanlara böler (boşlukları kırpar, tekrarları atar).</summary>
    public static List<string> Split(string? value) =>
        string.IsNullOrWhiteSpace(value)
            ? []
            : value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Distinct(StringComparer.CurrentCultureIgnoreCase)
                .ToList();

    /// <summary>Seçilen alanları saklanacak tek metne çevirir.</summary>
    public static string Join(IEnumerable<string>? values) =>
        string.Join(Separator, (values ?? [])
            .SelectMany(v => Split(v))
            .Distinct(StringComparer.CurrentCultureIgnoreCase));

    /// <summary>Elle girilmiş veya API'den gelen değeri standart biçime getirir ("A,B" → "A, B").</summary>
    public static string Normalize(string? value) => Join(Split(value));
}
