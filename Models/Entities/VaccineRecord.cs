using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace VeterinerKlinikSistemi.Models.Entities;

/// <summary>
/// Hayvana yapılan aşı kaydı. NextDueDate alanı aşı takvimi (hatırlatma) için kullanılır.
/// </summary>
public class VaccineRecord : IValidatableObject
{
    public int Id { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Hayvan seçiniz.")]
    [Display(Name = "Hayvan")]
    public int PetId { get; set; }

    [ValidateNever]
    [Display(Name = "Hayvan")]
    public Pet? Pet { get; set; }

    [Required(ErrorMessage = "Aşı adı zorunludur.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Aşı adı 2-100 karakter olmalıdır.")]
    [Display(Name = "Aşı Adı")]
    public string VaccineName { get; set; } = string.Empty;

    [DataType(DataType.Date)]
    [Display(Name = "Uygulama Tarihi")]
    public DateOnly AppliedDate { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Sonraki Doz Tarihi")]
    public DateOnly? NextDueDate { get; set; }

    [Display(Name = "Uygulayan Veteriner")]
    public int? VeterinarianId { get; set; }

    [ValidateNever]
    [Display(Name = "Uygulayan Veteriner")]
    public Veterinarian? Veterinarian { get; set; }

    [StringLength(500, ErrorMessage = "Not en fazla 500 karakter olabilir.")]
    [Display(Name = "Notlar")]
    public string? Notes { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (AppliedDate > DateOnly.FromDateTime(DateTime.Today))
        {
            yield return new ValidationResult(
                "Uygulama tarihi gelecekte olamaz.",
                new[] { nameof(AppliedDate) });
        }

        if (NextDueDate.HasValue && NextDueDate.Value <= AppliedDate)
        {
            yield return new ValidationResult(
                "Sonraki doz tarihi uygulama tarihinden sonra olmalıdır.",
                new[] { nameof(NextDueDate) });
        }
    }
}
