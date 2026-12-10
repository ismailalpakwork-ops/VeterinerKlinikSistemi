namespace VeterinerKlinikSistemi.DTOs;

/// <summary>Bir veterinerin seçilen hizmet için boş olduğu randevu aralığı.</summary>
public record TimeSlotDto(DateTime Start, DateTime End)
{
    public string Label => $"{Start:HH\\:mm} - {End:HH\\:mm}";
}
