using Microsoft.AspNetCore.Mvc;
using VeterinerKlinikSistemi.Services;

namespace VeterinerKlinikSistemi.Areas.Veteriner.Controllers;

/// <summary>Hekimin kendi haftalık çalışma saatleri (VetAvailability) — yalnızca görüntüleme.</summary>
public class ScheduleController : VetPanelControllerBase
{
    private readonly IVeterinarianService _veterinarianService;

    public ScheduleController(IVeterinarianService veterinarianService)
    {
        _veterinarianService = veterinarianService;
    }

    public async Task<IActionResult> Index()
    {
        // Id dışarıdan (URL) alınmaz; her zaman giriş yapan hesaba bağlı veteriner kaydı kullanılır.
        var vet = await _veterinarianService.GetCurrentVeterinarianAsync();
        if (vet is null)
            return View("NotLinked", "Hesabınız bir veteriner kaydına bağlı değil. Lütfen yönetici ile iletişime geçiniz.");

        return View(vet);
    }
}
