using VeterinerKlinikSistemi.Models.Entities;

namespace VeterinerKlinikSistemi.Services;

/// <summary>
/// Evcil hayvan yönetimi. Erişim kuralları (IDOR koruması):
///  - Admin: tüm hayvanlar.
///  - Uye: yalnızca sahibi olduğu hayvanlar.
///  - Veteriner: yalnızca kendisinden randevu almış hayvanlar (salt okunur).
/// Kapsam dışındaki bir Id istendiğinde kayıt hiç yokmuş gibi NotFound döner.
/// </summary>
public interface IPetService
{
    Task<List<Pet>> GetAccessiblePetsAsync();
    Task<ServiceResult<Pet>> GetByIdAsync(int id);

    /// <summary>Hayvanı görebilir mi? (Admin, sahibi veya ilgili veteriner.)</summary>
    Task<bool> CanViewAsync(int petId);

    /// <summary>Kullanıcının görebildiği hayvanların Id listesi (aşı takvimi gibi toplu sorgular için).</summary>
    Task<List<int>> GetAccessiblePetIdsAsync();

    Task<ServiceResult<Pet>> CreateAsync(Pet pet);
    Task<ServiceResult> UpdateAsync(Pet pet);
    Task<ServiceResult> DeleteAsync(int id);
}
