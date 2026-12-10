namespace VeterinerKlinikSistemi.Services;

/// <summary>
/// Service katmanındaki hata türleri. MVC, REST API ve MCP katmanları bu türe bakarak
/// uygun karşılığı üretir (ör. API'de NotFound → 404, Validation → 400, Conflict → 409).
/// </summary>
public enum ServiceErrorType
{
    None = 0,
    Validation = 1,
    NotFound = 2,
    Forbidden = 3,
    Conflict = 4
}

/// <summary>
/// İş kuralı sonucu. Servisler exception fırlatmak yerine bu nesneyi döner; böylece
/// üç farklı istemci katmanı (MVC, API, MCP) aynı sonucu kendi formatına çevirir.
/// </summary>
public class ServiceResult
{
    protected ServiceResult(bool succeeded, ServiceErrorType errorType, IReadOnlyList<string> errors)
    {
        Succeeded = succeeded;
        ErrorType = errorType;
        Errors = errors;
    }

    public bool Succeeded { get; }
    public ServiceErrorType ErrorType { get; }
    public IReadOnlyList<string> Errors { get; }

    /// <summary>Tüm hata mesajlarının tek satırlık hali (TempData / MCP cevabı için).</summary>
    public string ErrorMessage => string.Join(" ", Errors);

    public static ServiceResult Success() => new(true, ServiceErrorType.None, []);

    public static ServiceResult Invalid(params string[] errors) => new(false, ServiceErrorType.Validation, errors);
    public static ServiceResult Invalid(IEnumerable<string> errors) => new(false, ServiceErrorType.Validation, errors.ToList());

    /// <summary>
    /// Kayıt yok ya da kullanıcının erişimi yok. IDOR koruması için başkasına ait kayıtlarda da
    /// bu döner; böylece "kayıt var ama sizin değil" bilgisi sızdırılmaz.
    /// </summary>
    public static ServiceResult NotFound(string message = "Kayıt bulunamadı.") => new(false, ServiceErrorType.NotFound, [message]);

    public static ServiceResult Forbidden(string message = "Bu işlem için yetkiniz yok.") => new(false, ServiceErrorType.Forbidden, [message]);

    public static ServiceResult Conflict(string message) => new(false, ServiceErrorType.Conflict, [message]);
}

public class ServiceResult<T> : ServiceResult
{
    private ServiceResult(T data) : base(true, ServiceErrorType.None, []) => Data = data;

    private ServiceResult(ServiceErrorType errorType, IReadOnlyList<string> errors) : base(false, errorType, errors) { }

    public T? Data { get; }

    public static ServiceResult<T> Success(T data) => new(data);

    /// <summary>Başarısız bir genel sonucu (ör. doğrulama hatası) bu tipe taşır.</summary>
    public static ServiceResult<T> From(ServiceResult failure) =>
        failure.Succeeded
            ? throw new InvalidOperationException("Başarılı sonuç veri olmadan dönüştürülemez.")
            : new(failure.ErrorType, failure.Errors);

    public static new ServiceResult<T> Invalid(params string[] errors) => new(ServiceErrorType.Validation, errors);
    public static new ServiceResult<T> Invalid(IEnumerable<string> errors) => new(ServiceErrorType.Validation, errors.ToList());
    public static new ServiceResult<T> NotFound(string message = "Kayıt bulunamadı.") => new(ServiceErrorType.NotFound, [message]);
    public static new ServiceResult<T> Forbidden(string message = "Bu işlem için yetkiniz yok.") => new(ServiceErrorType.Forbidden, [message]);
    public static new ServiceResult<T> Conflict(string message) => new(ServiceErrorType.Conflict, [message]);
}
