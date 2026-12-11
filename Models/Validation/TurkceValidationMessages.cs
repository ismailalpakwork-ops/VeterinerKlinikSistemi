using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;

namespace VeterinerKlinikSistemi.Models.Validation;

/// <summary>
/// MVC'nin varsayılan İngilizce doğrulama mesajlarını Türkçeleştirir.
///  - Model binding mesajları ("The value 'x' is not valid" vb.)
///  - int/decimal/TimeOnly gibi null olamayan alanlara MVC'nin kendiliğinden eklediği
///    [Required] kuralının mesajı ("The X field is required.")
/// Bu mesajlar hem sunucu tarafında hem de istemci tarafı (data-val-*) doğrulamada kullanılır.
/// </summary>
public static class TurkceValidationMessages
{
    public static void UseTurkishValidationMessages(this MvcOptions options)
    {
        var m = options.ModelBindingMessageProvider;
        m.SetValueMustBeANumberAccessor(field => $"{field} alanı geçerli bir sayı olmalıdır.");
        m.SetAttemptedValueIsInvalidAccessor((value, field) => $"'{value}' değeri {field} alanı için geçersiz.");
        m.SetUnknownValueIsInvalidAccessor(field => $"{field} alanı için girilen değer geçersiz.");
        m.SetValueIsInvalidAccessor(value => $"'{value}' değeri geçersiz.");
        m.SetValueMustNotBeNullAccessor(_ => "Bu alan zorunludur.");
        m.SetMissingBindRequiredValueAccessor(field => $"{field} alanı zorunludur.");
        m.SetMissingKeyOrValueAccessor(() => "Değer zorunludur.");
        m.SetMissingRequestBodyRequiredValueAccessor(() => "İstek gövdesi boş olamaz.");
        m.SetNonPropertyAttemptedValueIsInvalidAccessor(value => $"'{value}' değeri geçersiz.");
        m.SetNonPropertyUnknownValueIsInvalidAccessor(() => "Girilen değer geçersiz.");
        m.SetNonPropertyValueMustBeANumberAccessor(() => "Alan geçerli bir sayı olmalıdır.");

        options.ModelMetadataDetailsProviders.Add(new ImplicitRequiredMessageProvider());
    }

    /// <summary>
    /// Mesajı belirtilmemiş [Required] kurallarına Türkçe mesaj verir. Ayrıca int, decimal, TimeOnly gibi
    /// null olamayan değer tiplerine açık bir [Required] ekler: aksi halde MVC istemci tarafında kendi
    /// oluşturduğu İngilizce mesajlı kuralı kullanır ("The X field is required.").
    /// </summary>
    private sealed class ImplicitRequiredMessageProvider : IValidationMetadataProvider
    {
        private const string Message = "{0} alanı zorunludur.";

        public void CreateValidationMetadata(ValidationMetadataProviderContext context)
        {
            var validators = context.ValidationMetadata.ValidatorMetadata;
            var existing = validators.OfType<RequiredAttribute>().ToList();

            foreach (var required in existing)
            {
                if (required.ErrorMessage is null && required.ErrorMessageResourceName is null)
                    required.ErrorMessage = Message;
            }

            var type = context.Key.ModelType;
            var isNonNullableValueType = type.IsValueType && Nullable.GetUnderlyingType(type) is null;

            if (existing.Count == 0 && isNonNullableValueType && context.Key.MetadataKind == ModelMetadataKind.Property)
                validators.Add(new RequiredAttribute { ErrorMessage = Message });
        }
    }
}
