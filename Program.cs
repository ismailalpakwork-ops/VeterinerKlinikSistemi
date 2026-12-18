using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Unicode;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol;
using VeterinerKlinikSistemi.Data;
using VeterinerKlinikSistemi.McpTools;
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

// MCP istemcileri (Claude Desktop vb.) çerez taşıyamaz; bu yüzden Identity'nin yerleşik Bearer token
// şeması eklenir. Belirteç /api/auth/token'dan alınır, Data Protection ile şifrelidir (ayrı bir gizli
// anahtar gerektirmez) ve kullanıcının kimliği ile rollerini taşır. Varsayılan şema çerez olarak kalır.
builder.Services.AddAuthentication()
    .AddBearerToken(IdentityConstants.BearerScheme, options =>
    {
        options.BearerTokenExpiration = TimeSpan.FromHours(8);
    });

const string McpPolicy = "McpKullanici";
builder.Services.AddAuthorization(options =>
{
    // /mcp yalnızca geçerli Bearer token ile çağrılabilir. Hangi verinin döneceğine
    // servisler token'daki kullanıcıya göre karar verir (sahiplik / IDOR kontrolü).
    options.AddPolicy(McpPolicy, policy => policy
        .AddAuthenticationSchemes(IdentityConstants.BearerScheme)
        .RequireAuthenticatedUser());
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
            "Klinik, hizmet ve veteriner listeleri, müsait veteriner araması, hayvanlarım ve aşı geçmişi, randevu, istatistik ve hizmet bazında ciro raporu uç noktaları. " +
            "Yetki gerektiren uç noktalar iki yolla çağrılabilir: aynı tarayıcıda /Account/Login üzerinden giriş yaparak (çerez) " +
            "veya POST /api/auth/token ile alınan belirteci 'Authorization: Bearer {accessToken}' başlığında göndererek.";
        return Task.CompletedTask;
    });
});

// MCP sunucusu (Streamable HTTP, /mcp). Araçlar McpTools/ altındadır ve yalnızca Service katmanını çağırır.
// Stateless mod: her MCP isteği kendi HTTP isteğinde, kendi DI scope'u (DbContext) ve kendi
// kullanıcısıyla (HttpContext.User) çalışır; oturumlar arasında kullanıcı bilgisi karışamaz.
var mcpJsonOptions = new JsonSerializerOptions(McpJsonUtilities.DefaultOptions);
mcpJsonOptions.Converters.Add(new JsonStringEnumConverter());
// Araç çıktılarındaki Türkçe karakterler (ö, ş, ı, İ...) "\u00F6" gibi kaçış dizisine çevrilmeden yazılır.
mcpJsonOptions.Encoder = JavaScriptEncoder.Create(UnicodeRanges.All);

builder.Services.AddMcpServer(options =>
    {
        options.ServerInfo = new() { Name = "veteriner-klinik", Title = "Veteriner Kliniği Randevu Sistemi", Version = "1.0.0" };
        options.ServerInstructions =
            "Veteriner kliniği randevu asistanı. Tarihler yyyy-MM-dd, saatler HH:mm (Türkiye saati) biçimindedir. " +
            "Randevu almak için: hayvanlarimi_listele → hizmetleri_listele → musait_veterinerleri_bul veya uygun_saatler → randevu_olustur. " +
            "Araçlar yalnızca giriş yapan kullanıcının kendi hayvanları ve randevularıyla çalışır.";
    })
    .WithHttpTransport(options => options.Stateless = true)
    .WithTools<CatalogTools>(mcpJsonOptions)
    .WithTools<AppointmentTools>(mcpJsonOptions)
    .WithTools<VaccineTools>(mcpJsonOptions);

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

// MCP uç noktası: POST /mcp. Token yoksa veya geçersizse 401 döner.
app.MapMcp("/mcp").RequireAuthorization(McpPolicy);

app.Run();
