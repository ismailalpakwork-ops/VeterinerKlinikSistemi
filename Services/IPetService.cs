using VeterinerKlinikSistemi.DTOs;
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

    // ---------------------------------------------------------------- Üye paneli ("Hayvanlarım")
    // Bu metotlar rolden bağımsız olarak YALNIZCA giriş yapan kullanıcının sahibi olduğu
    // hayvanlarla çalışır (Pet.OwnerId == UserId). Admin veya veteriner olsa bile başkasının
    // hayvanı bu kapsamda görünmez; başka bir Id verilirse kayıt hiç yokmuş gibi NotFound döner.

    Task<List<Pet>> GetMyPetsAsync();

    /// <summary>Kendi hayvanı; aşı kayıtları (yeniden eskiye) ve uygulayan veterinerle birlikte.</summary>
    Task<ServiceResult<Pet>> GetMyPetByIdAsync(int id);

    Task<List<int>> GetMyPetIdsAsync();

    /// <summary>
    /// Kendi hayvanını adıyla bulur (büyük/küçük harf ve Türkçe karakter duyarsız). Aynı adla birden
    /// fazla hayvan varsa Id ile seçilmesi istenir; başkasının hayvanı hiçbir zaman bulunmaz.
    /// </summary>
    Task<ServiceResult<Pet>> FindMyPetByNameAsync(string name);

    /// <summary>Sahip her zaman giriş yapan kullanıcıdır; istekteki OwnerId yok sayılır.</summary>
    Task<ServiceResult<Pet>> CreateMyPetAsync(Pet pet);

    Task<ServiceResult> UpdateMyPetAsync(Pet pet);

    /// <summary>Silme onay ekranı için kendi hayvanı ve bağlı randevu/aşı kaydı sayıları.</summary>
    Task<ServiceResult<PetDeletionSummaryDto>> GetMyPetDeletionSummaryAsync(int id);

    /// <summary>
    /// Kendi hayvanını siler (bağlı randevu ve aşı kayıtları da silinir). Başkasının hayvanı → NotFound,
    /// ileri tarihli aktif randevu varsa → Conflict.
    /// </summary>
    Task<ServiceResult> DeleteMyPetAsync(int id);
}
