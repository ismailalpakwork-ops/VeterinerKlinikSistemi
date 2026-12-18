using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace VeterinerKlinikSistemi.Models.Entities;

/// <summary>
/// Identity kullanıcısı. Üyeler (hayvan sahipleri), veterinerler ve adminler bu tabloda tutulur;
/// hangisi olduğu rol ile belirlenir.
/// </summary>
public class ApplicationUser : IdentityUser
{
    [Required(ErrorMessage = "Ad soyad zorunludur.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Ad soyad 2-100 karakter olmalıdır.")]
    [Display(Name = "Ad Soyad")]
    public string FullName { get; set; } = string.Empty;

    [Display(Name = "Kayıt Tarihi")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [Display(Name = "Hayvanları")]
    public ICollection<Pet> Pets { get; set; } = new List<Pet>();
}
