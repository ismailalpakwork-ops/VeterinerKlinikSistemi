using VeterinerKlinikSistemi.DTOs;

namespace VeterinerKlinikSistemi.Services;

/// <summary>
/// Raporlama: randevu ve hasta istatistikleri. Tüm hesaplar veritabanında LINQ (GroupBy/Count/Sum)
/// ile yapılır. Sistem geneli veriler içerdiği için yalnızca Admin erişebilir.
/// </summary>
public interface IStatisticsService
{
    Task<ServiceResult<StatisticsDto>> GetSummaryAsync();
}
