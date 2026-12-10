using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinikSistemi.Services;

/// <summary>
/// Varlık/DTO üzerindeki DataAnnotations ve IValidatableObject kurallarını çalıştırır.
/// MVC model binding bu kontrolü zaten yapar; ancak REST API ve MCP araçları da aynı
/// servisleri kullandığı için doğrulama Service katmanında bir kez daha (tek yerde) yapılır.
/// </summary>
internal static class EntityValidator
{
    public static ServiceResult Validate(object instance)
    {
        var results = new List<ValidationResult>();
        var isValid = Validator.TryValidateObject(
            instance, new ValidationContext(instance), results, validateAllProperties: true);

        return isValid
            ? ServiceResult.Success()
            : ServiceResult.Invalid(results.Select(r => r.ErrorMessage ?? "Geçersiz değer."));
    }
}
