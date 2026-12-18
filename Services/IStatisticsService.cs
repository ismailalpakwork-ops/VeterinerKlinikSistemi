using VeterinerKlinikSistemi.DTOs;

namespace VeterinerKlinikSistemi.Services;

/// <summary>
/// Raporlama: randevu ve hasta istatistikleri. Tüm hesaplar veritabanında LINQ (GroupBy/Count/Sum)
/// ile yapılır. Sistem geneli veriler içerdiği için yalnızca Admin erişebilir.
/// </summary>
public interface IStatisticsService
{
    Task<ServiceResult<StatisticsDto>> GetSummaryAsync();

    /// <summary>
    /// Hizmet türüne göre randevu sayısı ve ciro raporu. Tarih aralığı randevu başlangıcına göre
    /// süzülür; ciro yalnızca tamamlanan randevuların saklanan ücretlerinden hesaplanır.
    /// </summary>
    Task<ServiceResult<List<ServiceReportItemDto>>> GetServiceReportAsync(DateOnly? from = null, DateOnly? to = null);
}
