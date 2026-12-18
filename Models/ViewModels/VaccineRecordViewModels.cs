using Microsoft.AspNetCore.Mvc.Rendering;
using VeterinerKlinikSistemi.Models.Entities;

namespace VeterinerKlinikSistemi.Models.ViewModels;

/// <summary>Admin ve Veteriner panelindeki aşı kayıtları listesi (ortak görünüm modeli).</summary>
public class VaccineRecordListViewModel
{
    public List<VaccineRecord> Records { get; init; } = [];
    public List<Pet> Pets { get; init; } = [];
    public int? PetId { get; init; }

    /// <summary>Admin tüm kayıtları düzenleyebilir.</summary>
    public bool IsAdmin { get; init; }

    /// <summary>Veteriner panelinde giriş yapan hekimin Id'si (yalnızca kendi kayıtlarını düzenler).</summary>
    public int? MyVeterinarianId { get; init; }

    /// <summary>Düzenle/Sil butonlarını göstermek için. Asıl kontrol IVaccineService içindedir.</summary>
    public bool CanEdit(VaccineRecord record) =>
        IsAdmin || (MyVeterinarianId is not null && record.VeterinarianId == MyVeterinarianId);
}

/// <summary>Aşı kaydı ekleme/düzenleme formu. Formdan yalnızca <see cref="Record"/> alanları bağlanır.</summary>
public class VaccineRecordFormViewModel
{
    public VaccineRecord Record { get; set; } = new();

    public bool IsEdit => Record.Id != 0;

    public IEnumerable<SelectListItem> PetOptions { get; set; } = [];

    /// <summary>Yalnızca Admin için dolu; veteriner kaydı her zaman kendi adına girer.</summary>
    public IEnumerable<SelectListItem> VeterinarianOptions { get; set; } = [];

    /// <summary>Veteriner panelinde "Uygulayan veteriner" alanında gösterilecek ad.</summary>
    public string? FixedVeterinarianName { get; set; }

    /// <summary>Düzenleme ekranında hayvan değiştirilemez; adı bilgi olarak gösterilir.</summary>
    public string? PetDisplayName { get; set; }
}
