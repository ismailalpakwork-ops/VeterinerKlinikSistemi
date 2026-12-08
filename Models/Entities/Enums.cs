using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinikSistemi.Models.Entities;

public enum PetGender
{
    [Display(Name = "Bilinmiyor")] Bilinmiyor = 0,
    [Display(Name = "Erkek")] Erkek = 1,
    [Display(Name = "Dişi")] Disi = 2
}

public enum AppointmentStatus
{
    [Display(Name = "Beklemede")] Beklemede = 0,
    [Display(Name = "Onaylandı")] Onaylandi = 1,
    [Display(Name = "Tamamlandı")] Tamamlandi = 2,
    [Display(Name = "İptal Edildi")] IptalEdildi = 3
}
