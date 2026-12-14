using System.Globalization;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikSistemi.Data;
using VeterinerKlinikSistemi.Models.Entities;
using VeterinerKlinikSistemi.Models.Validation;
using VeterinerKlinikSistemi.Services;

var builder = WebApplication.CreateBuilder(args);

// Bağlantı dizesi appsettings.json'da DEĞİL, "dotnet user-secrets" içinde tutulur.
// Development ortamında CreateBuilder, user-secrets'ı otomatik olarak Configuration'a ekler.
// Dize bulunamazsa uygulama sessizce yanlış veritabanına bağlanmak yerine hemen hata verir (fail-fast).
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "'DefaultConnection' bulunamadı. Ayarlamak için: dotnet user-secrets set \"ConnectionStrings:DefaultConnection\" \"<bağlantı dizesi>\"");

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));

// ASP.NET Core Identity (rol destekli).
builder.Services
    .AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        // Ödev gereği Admin şifresi "sau" olduğu için Identity kuralları gevşek tutuldu;
        // yeni üyeler için güçlü şifre kuralı RegisterViewModel üzerinde uygulanır.
        options.Password.RequiredLength = 3;
        options.Password.RequireDigit = false;
        options.Password.RequireLowercase = false;
        options.Password.RequireUppercase = false;
        options.Password.RequireNonAlphanumeric = false;

        options.User.RequireUniqueEmail = true;
        options.SignIn.RequireConfirmedAccount = false;

        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddErrorDescriber<TurkceIdentityErrorDescriber>()
    .AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.LogoutPath = "/Account/Logout";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.Cookie.Name = "VetKlinik.Auth";
    options.Cookie.HttpOnly = true;
    options.ExpireTimeSpan = TimeSpan.FromHours(8);
    options.SlidingExpiration = true;

    // REST API istekleri giriş sayfasına yönlendirilmez: JSON istemcisi 302 + HTML yerine
    // doğrudan 401 (giriş yapılmamış) veya 403 (rol yetersiz) alır.
    options.Events.OnRedirectToLogin = context => RedirectOrStatus(context, StatusCodes.Status401Unauthorized);
    options.Events.OnRedirectToAccessDenied = context => RedirectOrStatus(context, StatusCodes.Status403Forbidden);

    static Task RedirectOrStatus(Microsoft.AspNetCore.Authentication.RedirectContext<Microsoft.AspNetCore.Authentication.Cookies.CookieAuthenticationOptions> context, int statusCode)
    {
        if (context.Request.Path.StartsWithSegments("/api"))
            context.Response.StatusCode = statusCode;
        else
            context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    }
});

// Service katmanı: MVC, REST API ve MCP araçları aynı servisleri kullanır (DbContext'e doğrudan erişmez).
// Hepsi Scoped: her HTTP isteği kendi DbContext'ini ve kullanıcı bilgisini kullanır.
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();
builder.Services.AddScoped<IAccountService, AccountService>();
builder.Services.AddScoped<IClinicService, ClinicService>();
builder.Services.AddScoped<IServiceItemService, ServiceItemService>();
builder.Services.AddScoped<IVeterinarianService, VeterinarianService>();
builder.Services.AddScoped<IPetService, PetService>();
builder.Services.AddScoped<IVaccineService, VaccineService>();
builder.Services.AddScoped<IAppointmentService, AppointmentService>();
builder.Services.AddScoped<IStatisticsService, StatisticsService>();

// Doğrulama mesajları (model binding + örtük zorunlu alan) Türkçe.
// REST API JSON'unda enum'lar sayı yerine adıyla yazılır (ör. "Status": "Onaylandi").
builder.Services.AddControllersWithViews(options => options.UseTurkishValidationMessages())
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// REST API dokümantasyonu: /openapi/v1.json (OpenAPI belgesi) ve /swagger (deneme arayüzü).
// Yalnızca /api altındaki uç noktalar belgelenir; açıklamalar controller'lardaki XML yorumlarından gelir.
builder.Services.AddOpenApi(options =>
{
    options.ShouldInclude = description => description.RelativePath?.StartsWith("api/") == true;
    options.AddDocumentTransformer((document, _, _) =>
    {
        document.Info.Title = "Veteriner Kliniği REST API";
        document.Info.Version = "v1";
        document.Info.Description =
            "Klinik, hizmet ve veteriner listeleri, müsait veteriner araması, randevu ve istatistik uç noktaları. " +
            "Yetki gerektiren uç noktalar için önce /Account/Login üzerinden giriş yapın (çerez ile kimlik doğrulama).";
        return Task.CompletedTask;
    });
});

var app = builder.Build();

// Migration + rol/Admin/örnek veri oluşturma.
using (var scope = app.Services.CreateScope())
{
    try
    {
        await DbSeeder.SeedAsync(scope.ServiceProvider);
    }
    catch (Exception ex)
    {
        app.Logger.LogCritical(ex, "Veritabanı hazırlanırken (migration/seed) hata oluştu.");
        throw;
    }
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "Veteriner Kliniği API v1");
        options.RoutePrefix = "swagger";
        options.DocumentTitle = "Veteriner Kliniği API";
    });
}

// Uygulama tr-TR kültüründe çalışır: ücret gibi ondalık alanlar "1500,50" biçiminde girilir/gösterilir.
// (İstemci tarafında virgüllü sayı desteği: wwwroot/js/validation-tr.js)
var turkish = new CultureInfo("tr-TR");
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(turkish),
    SupportedCultures = [turkish],
    SupportedUICultures = [turkish]
});

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

// Paneller: /Admin/... (yalnızca Admin), /Veteriner/... (yalnızca Veteriner rolü) ve
// /Uye/... (giriş yapan her kullanıcının kendi hayvanları ve randevuları).
app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
