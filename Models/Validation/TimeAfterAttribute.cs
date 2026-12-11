using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace VeterinerKlinikSistemi.Models.Validation;

/// <summary>
/// Bir saat alanının aynı nesnedeki başka bir saat alanından sonra olmasını zorunlu kılar
/// (ör. Kapanış &gt; Açılış, Bitiş &gt; Başlangıç).
/// Sunucu tarafında DataAnnotations olarak çalışır (MVC, REST API ve MCP aynı kuralı kullanır);
/// IClientModelValidator sayesinde tarayıcıda da jQuery Validation ile anında kontrol edilir
/// (istemci kuralı: wwwroot/js/validation-tr.js → "timeafter").
/// </summary>
[AttributeUsage(AttributeTargets.Property, AllowMultiple = false)]
public sealed class TimeAfterAttribute : ValidationAttribute, IClientModelValidator
{
    public TimeAfterAttribute(string otherProperty)
        : base("{0}, {1} değerinden sonra olmalıdır.")
    {
        OtherProperty = otherProperty;
    }

    public string OtherProperty { get; }

    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        var other = validationContext.ObjectType.GetProperty(OtherProperty);
        if (other is null)
            return new ValidationResult($"'{OtherProperty}' özelliği bulunamadı.");

        if (value is TimeOnly current &&
            other.GetValue(validationContext.ObjectInstance) is TimeOnly reference &&
            current <= reference)
        {
            var members = validationContext.MemberName is null ? null : new[] { validationContext.MemberName };
            return new ValidationResult(FormatErrorMessage(validationContext.DisplayName), members);
        }

        return ValidationResult.Success;
    }

    public override string FormatErrorMessage(string name) =>
        string.Format(ErrorMessageString, name, OtherProperty);

    public void AddValidation(ClientModelValidationContext context)
    {
        var displayName = context.ModelMetadata.GetDisplayName();
        Merge(context.Attributes, "data-val", "true");
        Merge(context.Attributes, "data-val-timeafter", FormatErrorMessage(displayName));
        Merge(context.Attributes, "data-val-timeafter-other", "*." + OtherProperty);
    }

    private static void Merge(IDictionary<string, string> attributes, string key, string value) =>
        attributes.TryAdd(key, value);
}
