using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace VeterinerKlinikSistemi.Models.Entities;

public class Pet : IValidatableObject
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Hayvan adı zorunludur.")]
    [StringLength(50, MinimumLength = 1, ErrorMessage = "Hayvan adı en fazla 50 karakter olabilir.")]
    [Display(Name = "Adı")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Tür zorunludur.")]
    [StringLength(50, ErrorMessage = "Tür en fazla 50 karakter olabilir.")]
    [Display(Name = "Tür")]
    public string Species { get; set; } = string.Empty;

    [StringLength(50, ErrorMessage = "Irk en fazla 50 karakter olabilir.")]
    [Display(Name = "Irk")]
    public string? Breed { get; set; }

    [EnumDataType(typeof(PetGender), ErrorMessage = "Geçerli bir cinsiyet seçiniz.")]
    [Display(Name = "Cinsiyet")]
    public PetGender Gender { get; set; } = PetGender.Bilinmiyor;

    [DataType(DataType.Date)]
    [Display(Name = "Doğum Tarihi")]
    public DateOnly? BirthDate { get; set; }

    [Range(typeof(decimal), "0.01", "999.99", ParseLimitsInInvariantCulture = true, ErrorMessage = "Kilo 0,01-999,99 kg arasında olmalıdır.")]
    [Display(Name = "Kilo (kg)")]
    public decimal? WeightKg { get; set; }

    [StringLength(500, ErrorMessage = "Not en fazla 500 karakter olabilir.")]
    [Display(Name = "Notlar")]
    public string? Notes { get; set; }

    [Display(Name = "Kayıt Tarihi")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Hayvan sahibinin kullanıcı Id'si. Formdan alınmaz, sunucu tarafında giriş yapan
    /// kullanıcıdan atanır (IDOR koruması).
    /// </summary>
    [ValidateNever]
    public string OwnerId { get; set; } = string.Empty;

    [ValidateNever]
    [Display(Name = "Sahibi")]
    public ApplicationUser? Owner { get; set; }

    [Display(Name = "Aşı Kayıtları")]
    public ICollection<VaccineRecord> VaccineRecords { get; set; } = new List<VaccineRecord>();
    [Display(Name = "Randevular")]
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (BirthDate.HasValue && BirthDate.Value > DateOnly.FromDateTime(DateTime.Today))
        {
            yield return new ValidationResult(
                "Doğum tarihi gelecekte olamaz.",
                new[] { nameof(BirthDate) });
        }
    }
}
