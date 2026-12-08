using Microsoft.EntityFrameworkCore;
using VeterinerKlinikSistemi.Data;

var builder = WebApplication.CreateBuilder(args);

// Bağlantı dizesi appsettings.json'da DEĞİL, "dotnet user-secrets" içinde tutulur.
// Development ortamında CreateBuilder, user-secrets'ı otomatik olarak Configuration'a ekler.
// Dize bulunamazsa uygulama sessizce yanlış veritabanına bağlanmak yerine hemen hata verir (fail-fast).
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "'DefaultConnection' bulunamadı. Ayarlamak için: dotnet user-secrets set \"ConnectionStrings:DefaultConnection\" \"<bağlantı dizesi>\"");

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));

// Add services to the container.
builder.Services.AddControllersWithViews();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
