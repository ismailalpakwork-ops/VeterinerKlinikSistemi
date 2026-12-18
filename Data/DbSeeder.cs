using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikSistemi.Models;
using VeterinerKlinikSistemi.Models.Entities;

namespace VeterinerKlinikSistemi.Data;

/// <summary>
/// Uygulama başlangıcında bekleyen migration'ları uygular; rolleri, Admin kullanıcısını ve
/// örnek klinik/veteriner/hizmet verilerini oluşturur. Her adım "yoksa ekle" mantığıyla
/// çalıştığı için uygulama her açıldığında tekrar çalışması güvenlidir.
/// </summary>
public static class DbSeeder
{
    // Ödev gereği sabit Admin hesabı.
    private const string AdminEmail = "b241200062@sakarya.edu.tr";
    private const string AdminPassword = "sau";
    private const string AdminFullName = "Sistem Yöneticisi";

    // Örnek veteriner giriş hesabı (sunumda veteriner panelini göstermek için).
    private const string DemoVetEmail = "ayse.yilmaz@patiklinik.com";
    private const string DemoVetPassword = "sau";

    public static async Task SeedAsync(IServiceProvider services)
    {
        var context = services.GetRequiredService<ApplicationDbContext>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();

        await context.Database.MigrateAsync();

        await SeedRolesAsync(roleManager);
        await EnsureUserAsync(userManager, AdminEmail, AdminPassword, AdminFullName, AppRoles.Admin);
        await SeedClinicDataAsync(context);

        var vetUser = await EnsureUserAsync(userManager, DemoVetEmail, DemoVetPassword, "Dr. Ayşe Yılmaz", AppRoles.Veteriner);
        await LinkVeterinarianToUserAsync(context, DemoVetEmail, vetUser.Id);
    }

    private static async Task SeedRolesAsync(RoleManager<IdentityRole> roleManager)
    {
        foreach (var role in AppRoles.All)
        {
            if (!await roleManager.RoleExistsAsync(role))
                ThrowIfFailed(await roleManager.CreateAsync(new IdentityRole(role)), $"'{role}' rolü");
        }
    }

    private static async Task<ApplicationUser> EnsureUserAsync(
        UserManager<ApplicationUser> userManager, string email, string password, string fullName, string role)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
        {
            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                FullName = fullName,
                EmailConfirmed = true
            };
            ThrowIfFailed(await userManager.CreateAsync(user, password), $"'{email}' kullanıcısı");
        }

        if (!await userManager.IsInRoleAsync(user, role))
            ThrowIfFailed(await userManager.AddToRoleAsync(user, role), $"'{email}' → {role} rol ataması");

        return user;
    }

    private static async Task SeedClinicDataAsync(ApplicationDbContext context)
    {
        if (await context.Clinics.AnyAsync())
            return;

        var clinic = new Clinic
        {
            Name = "Pati Veteriner Kliniği",
            Address = "Esentepe Kampüsü Yanı, Serdivan / Sakarya",
            Phone = "0264 555 12 34",
            Email = "iletisim@patiklinik.com",
            OpeningTime = new TimeOnly(9, 0),
            ClosingTime = new TimeOnly(18, 0)
        };

        clinic.ServiceItems = new List<ServiceItem>
        {
            new() { Name = "Genel Muayene", Description = "Genel sağlık kontrolü ve fiziksel muayene.", DurationMinutes = 30, Price = 500m },
            new() { Name = "Karma Aşı", Description = "Kedi/köpek karma aşı uygulaması.", DurationMinutes = 20, Price = 750m },
            new() { Name = "Kuduz Aşısı", Description = "Yıllık kuduz aşısı uygulaması.", DurationMinutes = 20, Price = 600m },
            new() { Name = "İç-Dış Parazit Uygulaması", Description = "Parazit kontrolü ve damla/tablet uygulaması.", DurationMinutes = 20, Price = 400m },
            new() { Name = "Diş Temizliği", Description = "Sedasyon altında diş taşı temizliği.", DurationMinutes = 60, Price = 1500m },
            new() { Name = "Kısırlaştırma Operasyonu", Description = "Genel anestezi altında kısırlaştırma.", DurationMinutes = 120, Price = 4000m }
        };

        var weekdays = new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday };

        clinic.Veterinarians = new List<Veterinarian>
        {
            new()
            {
                FullName = "Dr. Ayşe Yılmaz", Specialization = "Dahiliye, Aşılama, Dermatoloji, Küçük Hayvan",
                Phone = "0532 111 22 33", Email = DemoVetEmail,
                Availabilities = CreateAvailabilities(weekdays, new(9, 0), new(17, 0))
            },
            new()
            {
                FullName = "Dr. Mehmet Demir", Specialization = "Cerrahi, Diş Hekimliği",
                Phone = "0533 222 33 44", Email = "mehmet.demir@patiklinik.com",
                Availabilities = CreateAvailabilities(
                    new[] { DayOfWeek.Monday, DayOfWeek.Wednesday, DayOfWeek.Friday }, new(10, 0), new(18, 0))
            },
            new()
            {
                FullName = "Dr. Zeynep Kaya", Specialization = "Genel Muayene, Aşılama, Egzotik Hayvan",
                Phone = "0534 333 44 55", Email = "zeynep.kaya@patiklinik.com",
                Availabilities = CreateAvailabilities(
                    new[] { DayOfWeek.Tuesday, DayOfWeek.Thursday, DayOfWeek.Saturday }, new(9, 0), new(15, 0))
            }
        };

        // Hangi veterinerin hangi hizmetleri verebildiği (randevu alırken kontrol edilir).
        var services = clinic.ServiceItems.ToDictionary(s => s.Name);
        var vets = clinic.Veterinarians.ToList();
        AssignServices(vets[0], services, "Genel Muayene", "Karma Aşı", "Kuduz Aşısı", "İç-Dış Parazit Uygulaması", "Diş Temizliği");
        AssignServices(vets[1], services, "Genel Muayene", "Diş Temizliği", "Kısırlaştırma Operasyonu");
        AssignServices(vets[2], services, "Genel Muayene", "Karma Aşı", "Kuduz Aşısı", "İç-Dış Parazit Uygulaması");

        context.Clinics.Add(clinic);
        await context.SaveChangesAsync();
    }

    private static void AssignServices(Veterinarian vet, IReadOnlyDictionary<string, ServiceItem> services, params string[] names)
    {
        foreach (var name in names)
            vet.ServiceItems.Add(services[name]);
    }

    private static List<VetAvailability> CreateAvailabilities(IEnumerable<DayOfWeek> days, TimeOnly start, TimeOnly end) =>
        days.Select(d => new VetAvailability { DayOfWeek = d, StartTime = start, EndTime = end }).ToList();

    private static async Task LinkVeterinarianToUserAsync(ApplicationDbContext context, string vetEmail, string userId)
    {
        var vet = await context.Veterinarians.FirstOrDefaultAsync(v => v.Email == vetEmail);
        if (vet is not null && vet.UserId is null)
        {
            vet.UserId = userId;
            await context.SaveChangesAsync();
        }
    }

    private static void ThrowIfFailed(IdentityResult result, string what)
    {
        if (!result.Succeeded)
            throw new InvalidOperationException(
                $"Seed hatası ({what}): {string.Join("; ", result.Errors.Select(e => e.Description))}");
    }
}
