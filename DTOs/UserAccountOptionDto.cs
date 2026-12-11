namespace VeterinerKlinikSistemi.DTOs;

/// <summary>Veteriner kaydına bağlanabilecek ("Veteriner" rolündeki) kullanıcı hesabı.</summary>
public record UserAccountOptionDto(string Id, string FullName, string Email)
{
    public string Label => $"{FullName} ({Email})";
}
