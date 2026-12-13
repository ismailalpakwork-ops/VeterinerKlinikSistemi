\# Proje Anayasası - Veteriner Kliniği Randevu ve Hasta Takip Sistemi



\## Öğrenci \& Teslim Bilgileri

\- \*\*Öğrenci:\*\* İsmail Alpak - B241200062

\- \*\*Ders Grubu:\*\* 1. Öğretim A Grubu (Sakarya Üniversitesi - Web Programlama 2026-2027 Güz)

\- \*\*GitHub Deposu:\*\* https://github.com/ismailalpakwork-ops/VeterinerKlinikSistemi

\- \*\*Teslim \& Commit Kuralı:\*\* Bireysel proje. En az 10 farklı günde 10 farklı anlamlı Git commit atılacak. Commit mesajları tamamen doğal ve sade Türkçe/İngilizce yazılacak; commit açıklamalarına kesinlikle "Co-Authored-By: Codex" veya yapay zekâ ibaresi eklenmeyecek.



\## Teknoloji Yığını

\- ASP.NET Core MVC (.NET 10 LTS), C#

\- Entity Framework Core (Code First, Migrations), LINQ

\- ASP.NET Core Identity (Rol bazlı yetkilendirme)

\- ModelContextProtocol.AspNetCore (MCP C# SDK)

\- Bootstrap 5, HTML5, CSS3, JavaScript, jQuery



\## Değişmez Mimari Kurallar

1\. \*\*Tek Service Katmanı (DRY):\*\* MVC Controller'ları, REST API Controller'ları ve MCP Tool sınıfları doğrudan `DbContext` kullanmayacak. Tüm iş mantığı (randevu çakışma hesabı, müsaitlik kontrolü, filtreleme) `Services/` katmanında olacak.

2\. \*\*Güvenlik ve IDOR:\*\* 3 rol olacak (`Admin`, `Veteriner`, `Uye`). Seed data ile `b241200062@sakarya.edu.tr` e-postalı ve `sau` şifreli `Admin` kullanıcısı oluşturulacak. Üyeler URL'den ID değiştirerek başkasının hayvanını veya randevusunu göremeyecek.

3\. \*\*Gizli Bilgiler:\*\* Bağlantı dizeleri, şifreler ve API anahtarları kesinlikle `appsettings.json` içine yazılmayacak; `dotnet user-secrets` kullanılacak.

4\. \*\*REST API:\*\* Entity yerine DTO dönecek, LINQ sorguları kullanacak ve doğru HTTP durum kodları (`200`, `201`, `400`, `404`) verecek.

5\. \*\*MCP Sunucusu:\*\* En az 3 araç (`uygun\_saatler`, `asi\_takvimi`, `randevu\_olustur`) olacak, yetkilendirme ile korunacak ve sadece ilgili kullanıcının verisini döndürecek.

