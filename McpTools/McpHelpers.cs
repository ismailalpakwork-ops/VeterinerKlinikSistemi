using System.Globalization;
using ModelContextProtocol;
using VeterinerKlinikSistemi.Services;

namespace VeterinerKlinikSistemi.McpTools;

/// <summary>
/// MCP araçlarının ortak yardımcıları: tarih/saat ayrıştırma ve Service katmanı sonucunu
/// MCP cevabına çevirme. İş kuralı içermez; kurallar Services/ katmanındadır.
/// </summary>
internal static class McpHelpers
{
    public const string DateFormat = "yyyy-MM-dd";
    public const string TimeFormat = "HH:mm";

    public static DateOnly ParseDate(string value, string parameterName)
    {
        if (DateOnly.TryParseExact(value?.Trim(), DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
            return date;

        throw new McpException($"Geçersiz istek: '{parameterName}' {DateFormat} biçiminde olmalıdır (ör. 2026-12-20).");
    }

    public static TimeOnly ParseTime(string value, string parameterName)
    {
        if (TimeOnly.TryParseExact(value?.Trim(), TimeFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var time))
            return time;

        throw new McpException($"Geçersiz istek: '{parameterName}' {TimeFormat} biçiminde olmalıdır (ör. 14:30).");
    }

    /// <summary>
    /// Başarısız Service sonucunu McpException olarak fırlatır. SDK bu mesajı aracın
    /// hata cevabı (isError: true) olarak istemciye iletir; böylece model nedenini görür.
    /// </summary>
    public static void EnsureSuccess(ServiceResult result)
    {
        if (result.Succeeded)
            return;

        var prefix = result.ErrorType switch
        {
            ServiceErrorType.NotFound => "Bulunamadı",
            ServiceErrorType.Conflict => "Çakışma",
            ServiceErrorType.Forbidden => "Yetkisiz işlem",
            _ => "Geçersiz istek"
        };

        throw new McpException($"{prefix}: {result.ErrorMessage}");
    }

    public static T Unwrap<T>(ServiceResult<T> result)
    {
        EnsureSuccess(result);
        return result.Data!;
    }
}
