# Veteriner Kliniği Randevu ve Hasta Takip Sistemi — Proje Raporu

## 1. Öğrenci Bilgileri

| Alan | Bilgi |
|---|---|
| Öğrenci | İsmail Alpak |
| Öğrenci Numarası | B241200062 |
| Üniversite / Bölüm | Sakarya Üniversitesi — Bilişim Sistemleri Mühendisliği |
| Ders | Web Programlama (2026-2027 Güz Dönemi) |
| Grup | 1. Öğretim A Grubu |
| GitHub Deposu | https://github.com/ismailalpakwork-ops/VeterinerKlinikSistemi |

---

## Özet

Bu raporda, ASP.NET Core MVC (.NET 10) ile geliştirilen **Veteriner Kliniği Randevu ve Hasta Takip Sistemi** anlatılmaktadır. Sistem; yönetici, veteriner hekim ve hayvan sahibi (üye) olmak üzere üç rol için ayrı paneller sunar. Üyeler evcil hayvanlarını kaydedip uygun veteriner ve saati seçerek randevu alabilir; veteriner hekimler randevuları onaylayıp muayene ve aşı kaydı girebilir; yönetici ise klinik, hizmet, veteriner (çoklu uzmanlık alanıyla), çalışma saatleri, tüm randevular ve aşı kayıtlarını yönetir.

Projenin temel tasarım kararı, tüm iş kurallarının tek bir **Service katmanında** toplanmasıdır. Web arayüzü (MVC), REST API ve MCP (Model Context Protocol) sunucusu bu katmanı ortak kullanır; böylece randevu çakışma kontrolü, müsaitlik hesabı ve sahiplik (IDOR) kontrolü her erişim yolunda aynı şekilde uygulanır. Randevu çakışmaları basit bir aralık kesişim kuralı ve `Serializable` izolasyonlu transaction ile önlenmiştir. Gizli bilgiler `dotnet user-secrets` ile kaynak kod dışında tutulmuş, tüm formlar CSRF korumasından geçirilmiştir.

**Anahtar kelimeler:** ASP.NET Core MVC, Entity Framework Core, Identity, katmanlı mimari, REST API, LINQ, MCP, randevu çakışması, IDOR.

---

## İçindekiler

1. [Öğrenci Bilgileri](#1-öğrenci-bilgileri)
2. [Projenin Amacı ve Kapsamı](#2-projenin-amacı-ve-kapsamı)
3. [Kullanılan Teknolojiler](#3-kullanılan-teknolojiler)
4. [Katmanlı Mimari ve Service Katmanı Tasarımı](#4-katmanlı-mimari-ve-service-katmanı-tasarımı)
5. [Veritabanı Varlıkları ve İlişkiler](#5-veritabanı-varlıkları-ve-ilişkiler-er-özeti)
6. [Rol Bazlı Yetkilendirme ve Güvenlik](#6-rol-bazlı-yetkilendirme-ve-güvenlik)
7. [Randevu Çakışma Algoritması](#7-randevu-çakışma-algoritması)
8. [REST API ve LINQ Filtreleme Uç Noktaları](#8-rest-api-ve-linq-filtreleme-uç-noktaları)
9. [MCP Sunucusu (/mcp)](#9-mcp-sunucusu-mcp)
10. [Kurulum ve Çalıştırma](#10-kurulum-ve-çalıştırma)
11. [Test Senaryoları](#11-test-senaryoları)
12. [Geliştirme Süreci](#12-geliştirme-süreci)
13. [Kısıtlar ve Geliştirme Önerileri](#13-kısıtlar-ve-geliştirme-önerileri)
14. [Sonuç](#14-sonuç)
15. [Kaynakça](#15-kaynakça)

---

## 2. Projenin Amacı ve Kapsamı

Bu proje, bir veteriner kliniğinin günlük işleyişini dijital ortama taşımak amacıyla geliştirilmiş web tabanlı bir **randevu ve hasta takip sistemidir**. Sistem; klinik yönetimini, veteriner hekimlerin çalışma takvimlerini, evcil hayvan (hasta) kayıtlarını, aşı takibini ve randevu süreçlerini tek bir uygulamada birleştirir.

### 2.1. Problem Tanımı

Küçük ve orta ölçekli veteriner kliniklerinde randevular çoğunlukla telefonla ya da defter üzerinden tutulur. Bu yöntem; aynı saate birden fazla randevu verilmesine, hekimin çalışmadığı saatlere randevu yazılmasına, aşı tarihlerinin unutulmasına ve hasta geçmişine ulaşmanın zorlaşmasına yol açar. Bu proje, söz konusu sorunları kural tabanlı bir randevu sistemi ve merkezi bir hasta kaydı ile çözmeyi hedefler.

### 2.2. Hedefler

Projenin temel hedefleri şunlardır:

- Hayvan sahiplerinin (üyelerin) evcil hayvanlarını kaydedip uygun veteriner ve saati seçerek **çevrim içi randevu** alabilmesi,
- Veteriner hekimlerin kendilerine gelen randevuları **onaylayıp reddedebilmesi**, tamamlanan randevulara **muayene kaydı** (not, teşhis, tedavi) girebilmesi ve hastalarının **aşı kayıtlarını** yönetebilmesi,
- Yöneticinin klinik, hizmet, veteriner ve çalışma saatlerini yönetebilmesi, **tüm randevuları** filtreleyip onaylayabilmesi, düzenleyebilmesi veya iptal edebilmesi ve sistem geneli **istatistikleri** ile hizmet bazında ciroyu izleyebilmesi,
- Aynı veteriner veya aynı hayvan için **çakışan randevuların** sistem tarafından engellenmesi,
- Uygulama verilerine **REST API** ve **MCP (Model Context Protocol)** sunucusu üzerinden de, aynı iş kuralları korunarak erişilebilmesi.

### 2.3. Kapsam

| Modül | İşlevler |
|---|---|
| Kimlik ve Hesap | Kayıt, giriş/çıkış, rol bazlı yönlendirme, hatalı girişlerde hesap kilitleme |
| Yönetici Paneli | Klinik, hizmet, veteriner (çoklu uzmanlık alanı) ve çalışma saati CRUD işlemleri; veterinere giriş hesabı bağlama; tüm randevuların yönetimi (filtreleme, onay, gerekçeli iptal, tamamlama, veteriner/hizmet/saat düzenleme, silme); aşı kaydı CRUD; özet panosu |
| Veteriner Paneli | Kendi randevularını filtreleme, onaylama, reddetme, tamamlama; muayene kaydı; kliniğindeki hastaların aşı kayıtlarını ekleme/düzenleme/silme; haftalık takvim |
| Üye Paneli | Evcil hayvan ekleme, düzenleme ve onaylı silme; müsait veteriner/saat arama, randevu alma ve iptal; salt okunur aşı takvimi |
| REST API | Klinik, hizmet, veteriner, müsaitlik, randevu, hayvan/aşı geçmişi, istatistik ve hizmet bazında ciro raporu uç noktaları (Swagger ile belgelenmiş; çerez veya Bearer token ile) |
| MCP Sunucusu | MCP istemcilerinin randevu sorgulayıp oluşturabildiği, aşı takvimini hayvan adıyla sorgulayabildiği `/mcp` uç noktası |

### 2.4. Gereksinimler

**İşlevsel gereksinimler:**

| No | Gereksinim |
|---|---|
| İG-1 | Kullanıcı e-posta ve şifre ile kayıt olabilmeli; kayıt olan kullanıcıya otomatik olarak `Uye` rolü verilmeli. |
| İG-2 | Yönetici klinik, hizmet, veteriner ve veterinerin haftalık çalışma saatlerini ekleyip güncelleyip silebilmeli; bir veterinere birden fazla uzmanlık alanı atayabilmeli. |
| İG-3 | Üye kendi evcil hayvanlarını ekleyip düzenleyebilmeli ve onay ekranından geçerek silebilmeli; başkasının hayvanını görememeli. |
| İG-4 | Üye, hizmet ve gün seçerek müsait veterinerleri ve boş saatleri görebilmeli, randevu alabilmeli. |
| İG-5 | Sistem çakışan ve çalışma saati dışındaki randevuları reddetmeli. |
| İG-6 | Veteriner yalnızca kendi randevularını görmeli; onaylama, reddetme, tamamlama ve muayene kaydı girebilmeli. |
| İG-7 | Veteriner ve yönetici aşı kaydı ekleyip düzenleyip silebilmeli; üye, hayvanlarının yaklaşan ve gecikmiş aşılarını salt okunur görebilmeli. |
| İG-8 | Veriler REST API ve MCP sunucusu üzerinden de aynı kurallarla erişilebilir olmalı. |
| İG-9 | Yönetici tüm randevuları durum ve tarihe göre filtreleyebilmeli; onaylama, gerekçeli ret/iptal, tamamlama, düzenleme (veteriner, hizmet, saat) ve onaylı silme yapabilmeli. |
| İG-10 | Randevunun ücreti oluşturulduğu anda saklanmalı; hizmet ücreti sonradan değişse de geçmiş randevuların ücreti ve ciro raporu değişmemeli. |

**İşlevsel olmayan gereksinimler:**

- **Güvenlik:** Rol bazlı yetkilendirme, IDOR ve CSRF koruması, gizli bilgilerin kaynak kod dışında tutulması.
- **Tutarlılık:** Eş zamanlı isteklerde bile aynı saate iki randevu verilmemesi.
- **Sürdürülebilirlik:** İş kurallarının tek yerde yazılması (DRY), arayüz tabanlı bağımlılık enjeksiyonu.
- **Kullanılabilirlik:** Türkçe arayüz ve doğrulama mesajları, duyarlı (responsive) tasarım, `tr-TR` sayı biçimi.

### 2.5. Ekran Görüntüleri

Aşağıdaki görüntüler uygulama `http` profiliyle yerelde çalışırken, örnek üye hesabı ve örnek randevu/aşı verileriyle alınmıştır.

**Ana sayfa:** Ziyaretçiyi karşılayan, giriş/üye olma ve randevu alma kısayollarını içeren ana sayfa.

![Ana sayfa](docs/screenshots/01-ana-sayfa.png)

**Yönetici paneli — Randevu Yönetimi:** Admin tüm randevuları tarih, durum, klinik ve veterinere göre filtreler; bekleyen randevuyu onaylar, gerekçe yazarak reddeder, tamamlar veya siler; saati gelmemiş randevuyu **Düzenle** ile başka bir hekime, hizmete veya saate taşır.

![Yönetici randevu yönetimi](docs/screenshots/02-admin-panel.png)

**Veteriner paneli — Randevularım:** Veteriner yalnızca kendi randevularını görür; onaylı randevuyu iptal edebilir, tamamlanan randevuya muayene notu girer.

![Veteriner randevu ekranı](docs/screenshots/03-veteriner-panel.png)

**Üye paneli — Randevu Al:** Üye hayvanını ve hizmeti seçer; hizmeti veren hekim ve tarih seçildiğinde, hekimin çalışma saatleri ve dolu randevuları dikkate alınarak hesaplanan boş saatler listelenir.

![Üye randevu alma ekranı](docs/screenshots/04-uye-randevu.png)

---

## 3. Kullanılan Teknolojiler

| Teknoloji | Kullanım Amacı |
|---|---|
| **ASP.NET Core MVC (.NET 10 LTS)**, C# | Uygulama çatısı; Area yapısı ile Admin / Veteriner / Üye panelleri |
| **Entity Framework Core 10 (Code First)** | ORM; varlık sınıflarından veritabanı şemasının Migration'larla üretilmesi |
| **Microsoft SQL Server (LocalDB)** | İlişkisel veritabanı (`Microsoft.EntityFrameworkCore.SqlServer`) |
| **LINQ** | Filtreleme, gruplama, istatistik ve müsaitlik sorguları |
| **ASP.NET Core Identity** | Kullanıcı, rol, şifre ve oturum yönetimi; çerez ve Bearer token kimlik doğrulaması |
| **Bootstrap 5**, HTML5, CSS3 | Duyarlı (responsive) arayüz |
| **JavaScript / jQuery**, jQuery Validation | İstemci tarafı doğrulama, dinamik saat seçimi, Türkçe ondalık sayı desteği |
| **Swagger / OpenAPI** (`Microsoft.AspNetCore.OpenApi`, `Swashbuckle.AspNetCore.SwaggerUI`) | REST API dokümantasyonu ve deneme arayüzü |
| **ModelContextProtocol.AspNetCore** (MCP C# SDK) | `/mcp` adresinde Streamable HTTP MCP sunucusu |
| **dotnet user-secrets** | Bağlantı dizesi gibi gizli yapılandırmaların kaynak kod dışında tutulması |
| **Git / GitHub** | Sürüm kontrolü ve proje teslimi |

---

## 4. Katmanlı Mimari ve Service Katmanı Tasarımı

Uygulama, sorumlulukların ayrıldığı katmanlı bir mimariye sahiptir. Üç farklı istemci katmanı (MVC, REST API, MCP) **tek bir Service katmanını** paylaşır; hiçbir Controller veya MCP aracı `DbContext` nesnesine doğrudan erişmez.

```mermaid
flowchart TD
    MVC["MVC Controller'ları<br/>Areas: Admin, Veteriner, Uye"]
    API["REST API Controller'ları<br/>Controllers/Api - DTO döner"]
    MCP["MCP Araçları<br/>McpTools - Bearer token"]
    SVC["Services katmanı - iş mantığı<br/>Yetki kapsamı, çakışma kontrolü,<br/>müsaitlik, filtreleme, istatistik"]
    CTX["ApplicationDbContext - EF Core"]
    SQL[("SQL Server")]

    MVC --> SVC
    API --> SVC
    MCP --> SVC
    SVC --> CTX
    CTX --> SQL
```

### 4.1. Klasör Yapısı

| Klasör | İçerik |
|---|---|
| `Areas/Admin`, `Areas/Veteriner`, `Areas/Uye` | Role özel paneller (Controller, View, ViewModel) |
| `Controllers/` | Ana sayfa ve hesap işlemleri |
| `Controllers/Api/` | REST API Controller'ları |
| `McpTools/` | MCP sunucu araçları |
| `Services/` | Arayüz (`I...Service`) ve uygulamalarıyla iş mantığı katmanı |
| `DTOs/` | Servis ve API veri transfer nesneleri |
| `Models/Entities/` | EF Core varlık sınıfları |
| `Models/Validation/` | Özel doğrulama nitelikleri ve Türkçe doğrulama mesajları |
| `Models/ViewModels/` | Paneller arasında ortak görünüm modelleri (ör. aşı kaydı formu ve listesi) |
| `Data/` | `ApplicationDbContext`, Migration'lar ve başlangıç verisi (`DbSeeder`) |
| `wwwroot/` | CSS, JavaScript (ör. `js/validation-tr.js`) ve istemci kütüphaneleri |

### 4.2. Service Katmanı

| Servis | Sorumluluk |
|---|---|
| `IAccountService` | Kayıt (otomatik `Uye` rolü), giriş, hesap kilitleme, Bearer token üretimi |
| `ICurrentUserService` | Oturumdaki kullanıcının kimliği ve rolleri |
| `IClinicService` | Klinik yönetimi |
| `IServiceItemService` | Hizmet (muayene, aşı, operasyon vb.) yönetimi |
| `IVeterinarianService` | Veteriner, çoklu uzmanlık alanı, çalışma saatleri, verilebilen hizmetler, çalışma aralığı hesabı |
| `IPetService` | Evcil hayvan işlemleri; sahiplik kapsamı; silme öncesi bağlı kayıt özeti ve onaylı silme |
| `IVaccineService` | Aşı kaydı CRUD (Admin ve veteriner kapsamı), aşı takvimi ve hayvan bazında aşı geçmişi (REST ve MCP ortak) |
| `IAppointmentService` | Müsait saat hesabı, çakışma kontrolü, randevu oluşturma ve durum geçişleri (veteriner ve yönetici için ortak kurallar) |
| `IStatisticsService` | LINQ gruplama sorgularıyla istatistikler |

Tasarımın temel ilkeleri:

- **DRY:** Çakışma kuralı, müsaitlik hesabı ve sahiplik kontrolü yalnızca bir kez, servis katmanında yazılmıştır. Böylece MVC, API ve MCP katmanları aynı kuralları uygular.
- **`ServiceResult` deseni:** Servisler istisna fırlatmak yerine `Success`, `Invalid`, `NotFound`, `Forbidden` ve `Conflict` türünde sonuç döner. API katmanı bu sonucu doğrudan HTTP durum koduna (`400`, `404`, `403`, `409`) çevirir; MVC katmanı aynı sonucu `ModelState` hatasına veya bilgi mesajına, MCP katmanı ise araç hata mesajına dönüştürür.
- **Bağımlılık Enjeksiyonu:** Tüm servisler `Scoped` olarak kaydedilir; her HTTP isteği kendi `DbContext` örneği ve kullanıcı bağlamıyla çalışır.
- **İnce Controller:** Controller'lar yalnızca isteği alır, servisi çağırır ve sonucu görünüme ya da HTTP yanıtına çevirir; iş kuralı içermez.

### 4.3. Bir İsteğin Katmanlardan Geçişi (Örnek: Randevu Alma)

1. Üye, `/Uye/Appointments/Create` formunu doldurur ve gönderir (Anti-Forgery token ile).
2. `Uye` Area'sındaki `AppointmentsController`, formu `AppointmentCreateDto` nesnesine bağlar ve `IAppointmentService.CreateOwnerAppointmentAsync` metodunu çağırır.
3. Servis; sahiplik, veteriner–hizmet uygunluğu, çalışma saati ve çakışma kontrollerini yapar ve kaydı `ApplicationDbContext` üzerinden veritabanına yazar.
4. Dönen `ServiceResult` başarılıysa kullanıcı randevu listesine yönlendirilir; başarısızsa hata mesajı forma yansıtılır.

Aynı akış REST API'de `POST /api/appointments`, MCP'de ise `randevu_olustur` aracıyla tetiklenir ve **aynı servis metodu** çalışır.

---

## 5. Veritabanı Varlıkları ve İlişkiler (ER Özeti)

Veritabanı EF Core Code First yaklaşımıyla tasarlanmış, şema Migration'larla oluşturulmuştur (`InitialCreate`, `VeterinerHizmetIliskisi`, `VeterinerMuayeneKaydi`, `RandevuUcretiVeUzmanlikUzunlugu`). Identity tabloları (`AspNetUsers`, `AspNetRoles` vb.) `IdentityDbContext<ApplicationUser>` üzerinden aynı veritabanında yer alır.

### 5.1. Varlıklar

| Varlık | Önemli Alanlar | Açıklama |
|---|---|---|
| `ApplicationUser` | FullName, Email, CreatedAt | Identity kullanıcısı (üye, veteriner veya yönetici) |
| `Clinic` | Name (benzersiz), Address, Phone, OpeningTime, ClosingTime, IsActive | Klinik ve çalışma saatleri |
| `ServiceItem` | Name, DurationMinutes (10–240), Price, IsActive, ClinicId | Klinikte verilen hizmet; süre randevu bitişini belirler |
| `Veterinarian` | FullName, Specialization, ClinicId, UserId (opsiyonel, benzersiz) | Veteriner hekim; giriş hesabına bağlanabilir. `Specialization` birden fazla uzmanlık alanını virgülle ayrılmış olarak tutar (en fazla 300 karakter) |
| `VetAvailability` | VeterinarianId, DayOfWeek, StartTime, EndTime | Haftalık çalışma aralığı |
| `Pet` | Name, Species, Breed, Gender, BirthDate, WeightKg, OwnerId | Evcil hayvan (hasta) |
| `VaccineRecord` | PetId, VaccineName, AppliedDate, NextDueDate, VeterinarianId | Aşı kaydı ve sonraki doz tarihi |
| `Appointment` | PetId, VeterinarianId, ServiceItemId, StartTime, EndTime, Price, Status, Notes, CancellationReason, ExaminationNotes, Diagnosis, Treatment, ExaminedAt | Randevu ve muayene kaydı; `Price` randevu oluşturulduğu andaki hizmet ücretidir |

Randevu durumları: `Beklemede → Onaylandı → Tamamlandı` veya `İptal Edildi`.

### 5.2. İlişkiler

```mermaid
erDiagram
    ApplicationUser ||--o{ Pet : "sahibidir (Cascade)"
    ApplicationUser |o--o| Veterinarian : "giriş hesabı (Restrict)"
    Clinic ||--o{ Veterinarian : "çalıştırır (Restrict)"
    Clinic ||--o{ ServiceItem : "sunar (Restrict)"
    Veterinarian ||--o{ VeterinarianServiceItems : "verebilir"
    ServiceItem ||--o{ VeterinarianServiceItems : "verilir"
    Veterinarian ||--o{ VetAvailability : "çalışma saati (Cascade)"
    Pet ||--o{ VaccineRecord : "aşı kaydı (Cascade)"
    Pet ||--o{ Appointment : "randevu (Cascade)"
    Veterinarian ||--o{ Appointment : "randevu (Restrict)"
    ServiceItem ||--o{ Appointment : "hizmet (Restrict)"
    Veterinarian |o--o{ VaccineRecord : "uygular (Restrict)"

    ApplicationUser {
        string Id PK
        string FullName
        string Email
        datetime CreatedAt
    }
    Clinic {
        int Id PK
        string Name UK
        string Address
        string Phone
        time OpeningTime
        time ClosingTime
        bool IsActive
    }
    ServiceItem {
        int Id PK
        string Name
        int DurationMinutes
        decimal Price
        bool IsActive
        int ClinicId FK
    }
    Veterinarian {
        int Id PK
        string FullName
        string Specialization "virgülle ayrılmış liste"
        bool IsActive
        int ClinicId FK
        string UserId FK "opsiyonel ve benzersiz"
    }
    VeterinarianServiceItems {
        int VeterinariansId PK, FK
        int ServiceItemsId PK, FK
    }
    VetAvailability {
        int Id PK
        int VeterinarianId FK
        int DayOfWeek
        time StartTime
        time EndTime
    }
    Pet {
        int Id PK
        string Name
        string Species
        string Breed
        int Gender
        date BirthDate
        decimal WeightKg
        string OwnerId FK
    }
    VaccineRecord {
        int Id PK
        int PetId FK
        string VaccineName
        date AppliedDate
        date NextDueDate
        int VeterinarianId FK "opsiyonel"
    }
    Appointment {
        int Id PK
        int PetId FK
        int VeterinarianId FK
        int ServiceItemId FK
        datetime StartTime
        datetime EndTime
        decimal Price "oluşturulduğu andaki ücret"
        int Status
        string CancellationReason
        string Diagnosis
    }
```

İlişkilerin anlamı kısaca şöyledir: Bir üyenin birden çok hayvanı olabilir; her hayvanın aşı kayıtları ve randevuları vardır. Bir randevu tam olarak bir hayvanı, bir veterineri ve bir hizmeti bağlar. Veteriner ile hizmet arasındaki çoka çok ilişki, bir hekimin hangi hizmetleri verebildiğini belirler ve müsait veteriner aramasında kullanılır.

### 5.3. Veri Bütünlüğü Önlemleri

- Randevu ve çalışma saati tablolarında `CHECK` kısıtı: `EndTime > StartTime`.
- Veteriner ve hizmet silindiğinde geçmiş randevu kayıtları korunur (`Restrict`); bu, SQL Server'daki çoklu cascade yolu sorununu da önler.
- Çakışma sorgularını hızlandırmak için `(VeterinarianId, StartTime)` indeksi; aşı takvimi için `NextDueDate` indeksi.
- Ücret ve kilo alanları için ondalık hassasiyet (`decimal(10,2)`, `decimal(5,2)`).
- Veterinerin çoklu uzmanlık alanı ayrı bir tablo açılmadan `Specialization` (`nvarchar(300)`) sütununda `Cerrahi, Dahiliye` biçiminde saklanır. Kayıt sırasında liste standart biçime getirilir; önerilen on alanın tamamı bu sütuna sığar, en az bir alan seçilmesi zorunludur.
- Randevu ücreti `Appointment.Price` sütununda saklanır. Hizmet ücreti sonradan değiştirilse bile geçmiş randevuların ücreti ve ciro raporu değişmez; `RandevuUcretiVeUzmanlikUzunlugu` migration'ı mevcut randevuların ücretini hizmet tablosundan doldurur.

### 5.4. Başlangıç Verisi (Seed)

Uygulama ilk çalıştırıldığında `DbSeeder` sınıfı aşağıdaki verileri "yoksa ekle" mantığıyla oluşturur:

- `Admin`, `Veteriner` ve `Uye` rolleri,
- `b241200062@sakarya.edu.tr` / `sau` bilgileriyle **Admin** kullanıcısı,
- Örnek klinik (*Pati Veteriner Kliniği*),
- 6 hizmet: Genel Muayene, Karma Aşı, Kuduz Aşısı, İç-Dış Parazit Uygulaması, Diş Temizliği, Kısırlaştırma Operasyonu,
- 3 veteriner ve haftalık çalışma saatleri: Dr. Ayşe Yılmaz (Dahiliye, Aşılama, Dermatoloji, Küçük Hayvan), Dr. Mehmet Demir (Cerrahi, Diş Hekimliği), Dr. Zeynep Kaya (Genel Muayene, Aşılama, Egzotik Hayvan),
- Dr. Ayşe Yılmaz için `ayse.yilmaz@patiklinik.com` / `sau` giriş hesabı (Veteriner rolü).

---

## 6. Rol Bazlı Yetkilendirme ve Güvenlik

### 6.1. Roller

| Rol | Yetkiler | Erişim |
|---|---|---|
| **Admin** | Klinik, hizmet, veteriner ve çalışma saati yönetimi; tüm randevuların yönetimi ve düzenlenmesi; tüm aşı kayıtları; istatistik ve ciro raporu API'si | `/Admin/...`, `GET /api/statistics`, `GET /api/statistics/services` |
| **Veteriner** | Yalnızca kendisine alınan randevuları görme, onaylama, reddetme, tamamlama, muayene kaydı; kliniğindeki hastalara aşı kaydı girme, kendi girdiği aşı kayıtlarını düzenleme/silme | `/Veteriner/...` |
| **Uye** | Kendi evcil hayvanları (ekleme, düzenleme, onaylı silme), randevuları ve salt okunur aşı takvimi | `/Uye/...`, `/api/appointments`, `/api/pets`, `/mcp` |

Rol kontrolü, Admin ve Veteriner Area'larının temel Controller sınıflarında (`AdminControllerBase`, `VetPanelControllerBase`) `[Authorize(Roles = ...)]` niteliği ile uygulanır; Üye paneli (`MemberPanelControllerBase`) `[Authorize]` ile korunur ve yalnızca oturumdaki kullanıcının kendi verisini gösterir. Yeni kayıt olan kullanıcıya otomatik olarak `Uye` rolü atanır. Rol adları yazım hatalarını önlemek için `AppRoles` sınıfında sabit olarak tutulur.

### 6.2. Rollere Göre Kullanım Senaryoları

**Admin:**
1. `b241200062@sakarya.edu.tr` / `sau` ile giriş yapar ve özet panosunu görür.
2. Klinik bilgilerini ve açılış–kapanış saatlerini düzenler.
3. Hizmet ekler (süre ve ücret ile).
4. Veteriner ekler, bir veya birden fazla uzmanlık alanını (Genel Muayene, Cerrahi, Dahiliye, Diş Hekimliği, Aşılama, Dermatoloji, Göz Hastalıkları, Doğum ve Jinekoloji, Küçük Hayvan, Egzotik Hayvan) işaretler, verebileceği hizmetleri seçer ve isterse bir kullanıcı hesabına bağlar (veya yeni veteriner hesabı oluşturur). Uzmanlık alanları listelerde rozet olarak görünür.
5. Veterinerin haftalık çalışma saatlerini tanımlar.
6. **Randevular** menüsünden tüm randevuları durum, tarih, klinik ve veterinere göre filtreler; bekleyen randevuyu onaylar, gerekçe yazarak reddeder/iptal eder, saati gelen randevuyu tamamlar veya onay ekranından geçerek kalıcı olarak siler. Saati gelmemiş bekleyen veya onaylı bir randevunun veterinerini, hizmetini, saatini ve notunu **Düzenle** ekranından değiştirebilir.
7. **Aşı Kayıtları** menüsünden herhangi bir hayvan için aşı kaydı ekler, düzenler veya siler.

**Veteriner:**
1. Giriş yaptığında yalnızca kendi randevularını görür; durum ve tarihe göre filtreler.
2. `Beklemede` randevuyu onaylar veya gerekçe yazarak reddeder.
3. Saati gelen randevuyu tamamlar ve muayene notu, teşhis ve tedavi bilgisi girer.
4. **Aşı Kayıtları** menüsünden veya randevu detayındaki kısayoldan, kliniğinde randevusu olan bir hastaya aşı kaydı (aşı adı, uygulama tarihi, sonraki doz, not) ekler; yalnızca kendi girdiği kayıtları düzenleyip silebilir.
5. Haftalık takvim ekranında kendi programını izler.

**Üye:**
1. `/Account/Register` sayfasından kayıt olur.
2. Evcil hayvanını (tür, cins, cinsiyet, doğum tarihi, kilo) ekler, düzenler veya silmek istediğinde onay ekranında bağlı randevu ve aşı kaydı sayılarını görerek karar verir (ileri tarihli aktif randevusu olan hayvan silinemez).
3. Hizmet ve gün seçerek müsait veterinerleri ve boş saatleri listeler, uygun saati seçip randevu alır.
4. Randevularını izler; saati gelmemiş randevusunu iptal edebilir.
5. Aşı takviminde yaklaşan ve gecikmiş aşıları salt okunur olarak görür; aşı kayıtları veteriner veya yönetici tarafından girilir.

### 6.3. IDOR (Insecure Direct Object Reference) Koruması

Üyelerin URL'deki kimlik değerini değiştirerek başka bir kullanıcının hayvanına veya randevusuna erişmesi servis katmanında engellenir:

- Kimlik değeri ile yapılan her sorgu, kullanıcının **yetki kapsamına** göre daraltılmış bir `IQueryable` üzerinden çalışır (örneğin `Appointment.Pet.OwnerId == UserId`).
- Kapsam dışındaki bir kayıt istendiğinde, kaydın varlığını sızdırmamak için `403` yerine **`404 Bulunamadı`** döner.
- `Pet.OwnerId` gibi sahiplik alanları formdan alınmaz (`[ValidateNever]`); sunucu tarafında oturumdaki kullanıcıdan atanır.
- Veteriner yalnızca hesabına bağlı veteriner kaydının randevularını görebilir.
- Aşı kaydı yazma işlemleri yalnızca Admin ve Veteriner rolündedir. Veteriner yalnızca kendi kliniğinde randevusu olan hastalara kayıt ekleyebilir ve yalnızca kendi uyguladığı kayıtları düzenleyip silebilir; kapsam dışı kayıt kimliği `404` döner. Üyelerin aşı kayıtları üzerinde yazma yetkisi yoktur.
- Evcil hayvan silme işlemi yalnızca üyenin kendi hayvanları içinde aranır; başka bir kullanıcının hayvan kimliğiyle yapılan silme denemesi `404` döner.
- MCP araçlarında kullanıcı kimliği istemciden parametre olarak alınmaz; Bearer token'dan okunur.

**Örnek:** Üye A'nın hayvanının kimliği `5` olsun. Üye B tarayıcıda `/Uye/Pets/Details/5` adresini açarsa, sorgu yalnızca B'nin hayvanları içinde arandığı için kayıt bulunamaz ve "Bulunamadı" sayfası gösterilir. Aynı durum `/api/appointments/{id}` ve MCP `randevu_iptal_et` aracı için de geçerlidir.

### 6.4. CSRF Koruması

Tüm MVC panel Controller'larında ve `AccountController` üzerinde `[AutoValidateAntiforgeryToken]` niteliği bulunur. Böylece tüm `POST` istekleri Anti-Forgery token doğrulamasından geçer; formlar bu token'ı Razor Tag Helper'ları ile otomatik olarak üretir. Başka bir siteden gönderilen sahte form isteği geçerli token taşımadığı için reddedilir. Yeni eklenen aşı kaydı ekleme/düzenleme/silme, evcil hayvan silme ve yönetici randevu işlemleri (onay, ret, tamamlama, düzenleme, silme) de yalnızca `POST` ile ve bu koruma altında çalışır.

### 6.5. Gizli Bilgilerin Korunması (User Secrets)

Veritabanı bağlantı dizesi `appsettings.json` içine yazılmamış, **`dotnet user-secrets`** ile kaynak kod dışında saklanmıştır. Bu değerler kullanıcının profil klasöründe tutulduğu için Git deposuna hiçbir zaman girmez. Bağlantı dizesi bulunamazsa uygulama yanlış bir veritabanına bağlanmak yerine açıklayıcı bir hata vererek başlamaz (fail-fast). Bearer token'lar ayrı bir gizli anahtar gerektirmeden ASP.NET Core Data Protection ile şifrelenir.

### 6.6. Diğer Güvenlik Önlemleri

- **Hesap kilitleme:** 5 hatalı giriş denemesinden sonra hesap 5 dakika kilitlenir.
- **Güvenli çerez:** `HttpOnly` kimlik çerezi, 8 saatlik kayan oturum süresi.
- **API davranışı:** `/api` isteklerinde yetkisiz erişim giriş sayfasına yönlendirilmez; doğrudan `401` veya `403` döner.
- **Şifre kuralı:** Yeni üye kayıtlarında en az 6 karakter, harf ve rakam içeren şifre kuralı `RegisterViewModel` üzerinde uygulanır (Identity kuralları, ödev gereği `sau` şifreli yönetici hesabı için gevşek tutulmuştur).
- **Sunucu tarafı doğrulama:** Tüm varlıklarda Data Annotation ve `IValidatableObject` ile doğrulama; istemci tarafı doğrulama yalnızca kullanıcı deneyimi içindir.
- **Benzersiz e-posta:** Identity ayarlarında `RequireUniqueEmail` etkindir.
- **HTTPS ve HSTS:** Üretim ortamında HTTPS yönlendirmesi ve HSTS uygulanır.

---

## 7. Randevu Çakışma Algoritması

İki zaman aralığının çakışıp çakışmadığı tek bir kural ile belirlenir:

```
YeniBaşlangıç < MevcutBitiş  &&  YeniBitiş > MevcutBaşlangıç
```

Bu kural `Services/TimeRange.cs` içinde tanımlıdır ve veritabanı sorgularında aynı ifade LINQ ile yazılarak SQL'e çevrilir. Uçların değmesi çakışma sayılmaz; örneğin 10:00–10:30 randevusunun hemen ardından 10:30'da yeni bir randevu başlayabilir.

| Mevcut Randevu | Yeni Randevu | Sonuç |
|---|---|---|
| 10:00–10:30 | 10:30–11:00 | Çakışma yok (uçlar değiyor) |
| 10:00–10:30 | 10:15–10:45 | Çakışma var |
| 10:00–11:00 | 10:15–10:35 | Çakışma var (tamamen içinde) |
| 10:15–10:35 | 10:00–11:00 | Çakışma var (tamamen kapsıyor) |
| 10:00–10:30 (İptal Edildi) | 10:00–10:30 | Çakışma yok (iptal edilenler sayılmaz) |

### 7.1. Randevu Oluşturma Adımları

1. **Doğrulama:** Gelen DTO doğrulanır.
2. **Sahiplik:** Seçilen hayvan kullanıcının kapsamında değilse `404` döner.
3. **Veteriner–hizmet uygunluğu:** Veteriner ve hizmet aktif mi, aynı klinikte mi ve veteriner bu hizmeti verebiliyor mu kontrol edilir.
4. **Zaman hesabı:** Saniyeler atılır; `Bitiş = Başlangıç + Hizmet Süresi`. Geçmiş zamana veya 90 günden sonrasına randevu alınamaz.
5. **Çalışma saati:** Randevu aralığı, veterinerin o günkü çalışma aralığı ile kliniğin açılış–kapanış saatlerinin kesişimi içinde olmalıdır.
6. **Çakışma kontrolü ve kayıt:** İptal edilmemiş randevular arasında hem **veteriner** hem de **hayvan** için çakışma aranır. Bu kontrol ve kayıt işlemi **`Serializable` izolasyon seviyesinde tek bir transaction** içinde yapılır. Böylece aynı anda gelen iki istek aynı boş saati birlikte "boş" görüp çift randevu oluşturamaz; ikinci istek ilkinin kilidini bekler ve ardından çakışma hatası alır.

### 7.2. Müsait Saat Hesabı

- Veterinerin o günkü çalışma aralıkları (klinik saatleriyle kesiştirilmiş) alınır.
- O günün dolu randevuları **tek bir sorgu** ile çekilir.
- Aralık içinde **15 dakikalık adımlarla**, hizmet süresi kadar uzunlukta aday saatler üretilir.
- Geçmişte kalan ve mevcut randevularla çakışan adaylar elenir.
- Müsait veteriner aramasında aynı hesap, hizmeti verebilen her veteriner için çalıştırılır ve sonuçlar en erken boş saate göre sıralanır.

İptal edilen randevular hesaba katılmaz; iptal edilen saat diğer hastalar için yeniden boşalır.

**Örnek:** Veterinerin çalışma saati 09:00–12:00, klinik 08:30–18:00 açık, seçilen hizmet 30 dakikalık olsun ve 10:00–10:30 arasında bir randevu bulunsun. Aday başlangıç saatleri 09:00, 09:15, …, 11:30 şeklinde üretilir; 09:45, 10:00 ve 10:15 adayları mevcut randevuyla çakıştığı için listeden çıkarılır.

### 7.3. Randevu Durum Geçişleri

```
[Beklemede] ──Onayla──▶ [Onaylandı] ──Tamamla──▶ [Tamamlandı]
     │                       │
     └──İptal / Ret──▶ [İptal Edildi] ◀──İptal──┘
```

- Olağan akış `Beklemede → Onaylandı → Tamamlandı` şeklindedir; herhangi bir açık durumdan `İptal Edildi` durumuna geçilebilir.
- `Tamamlandı` ve `İptal Edildi` son durumlardır, değiştirilemez; `Beklemede` durumuna geri dönülemez.
- Üye yalnızca kendi, saati gelmemiş randevusunu iptal edebilir.
- Veteriner kendi randevusunu onaylar, iptal eder (reddeder) veya tamamlar; Admin, `/Admin/Appointments` ekranından tüm randevularda aynı geçişleri yapabilir. Veteriner ve yönetici işlemleri servis katmanında aynı geçiş metotlarını paylaşır.
- Yönetici bir randevuyu reddederken veya iptal ederken **gerekçe yazmak zorundadır** (3–300 karakter); gerekçe hayvan sahibinin randevu detayında gösterilir.
- Randevu kaydını kalıcı olarak yalnızca yönetici, onay ekranından geçerek silebilir; aktif randevular için silmek yerine iptal etmesi önerilir.
- `Tamamlandı` durumu yalnızca randevu saati geldikten sonra verilebilir.
- Yönetici, saati gelmemiş `Beklemede` veya `Onaylandı` randevuyu düzenleyebilir. Yeni saat için randevu alırken uygulanan kuralların tamamı (geçmiş tarih, 90 gün sınırı, çalışma saati, veteriner–hizmet uygunluğu, veteriner ve hayvan çakışması) aynı `Serializable` transaction içinde yeniden kontrol edilir; randevunun kendisi çakışma kontrolünden hariç tutulur. Veteriner veya saat değişirse randevu yeniden `Beklemede` durumuna alınır, hizmet değişirse bitiş saati ve ücret yeni hizmete göre hesaplanır.

### 7.4. Aşı Takvimi

Aşı takvimi, kullanıcının hayvanlarına ait aşı kayıtlarındaki `NextDueDate` alanına göre oluşturulur. Üye panelindeki **Aşı Takvimi** sayfası varsayılan olarak 90 gün ilerisine bakar (30, 90, 180 veya 365 gün seçilebilir), özet panosu 30 günü gösterir; hayvan detay sayfası, `GET /api/pets/{id}/vaccines` uç noktası ve MCP `asi_takvimi` aracı 365 günü esas alır. Her aşı için son uygulama tarihi, sıradaki doz tarihi ve kalan gün sayısı verilir; kalan gün negatifse aşı **gecikmiş** kabul edilir.

Aşı kayıtları yönetici (`/Admin/Vaccines`) ve veteriner (`/Veteriner/Vaccines`) panellerinden eklenir, düzenlenir ve silinir. Uygulama tarihi gelecekte olamaz, sonraki doz tarihi uygulama tarihinden sonra olmalıdır. Veteriner kayıt girdiğinde "uygulayan veteriner" her zaman kendisi olarak yazılır; kayıt başka bir hayvana taşınamaz. Takvim aynı aşının en son uygulamasını esas aldığı için yeni doz girildiğinde eski hatırlatma kendiliğinden kalkar.

---

## 8. REST API ve LINQ Filtreleme Uç Noktaları

API, entity yerine **DTO** döner, enum değerlerini adıyla yazar (ör. `"status": "Onaylandi"`) ve hataları standart `ProblemDetails` biçiminde iletir. Geliştirme ortamında belgeler `/swagger` (arayüz) ve `/openapi/v1.json` (OpenAPI belgesi) adreslerinde yer alır.

| Metot | Uç Nokta | Yetki | Açıklama | Durum Kodları |
|---|---|---|---|---|
| GET | `/api/clinics` | Herkese açık | Aktif klinikler | 200 |
| GET | `/api/clinics/{id}` | Herkese açık | Tek klinik | 200, 404 |
| GET | `/api/services?clinicId=` | Herkese açık | Aktif hizmetler, kliniğe göre filtre | 200, 404 |
| GET | `/api/services/{id}` | Herkese açık | Tek hizmet | 200, 404 |
| GET | `/api/veterinarians?clinicId=&serviceItemId=` | Herkese açık | Veterinerler, klinik ve hizmete göre filtre | 200 |
| GET | `/api/veterinarians/{id}` | Herkese açık | Veteriner, hizmetleri ve çalışma saatleri | 200, 404 |
| GET | `/api/veterinarians/available?serviceItemId=&date=&clinicId=&time=` | Herkese açık | Belirtilen gün/hizmet için müsait veterinerler ve boş saatleri | 200, 400, 404 |
| GET | `/api/veterinarians/{id}/slots?serviceItemId=&date=` | Herkese açık | Veterinerin boş saatleri | 200, 400, 404 |
| GET | `/api/appointments?status=&upcoming=` | Giriş yapmış kullanıcı | Kendi randevuları (ücret ve süre dahil), durum ve yaklaşan filtresi | 200, 401 |
| GET | `/api/appointments/{id}` | Giriş yapmış kullanıcı | Kendi randevusu | 200, 401, 404 |
| POST | `/api/appointments` | Giriş yapmış kullanıcı | Randevu oluşturma | 201, 400, 401, 404, 409 |
| GET | `/api/pets` | Giriş yapmış kullanıcı | Kendi hayvanları (randevu için gereken `petId`) | 200, 401 |
| GET | `/api/pets/{id}` | Giriş yapmış kullanıcı | Kendi hayvanı | 200, 401, 404 |
| GET | `/api/pets/{id}/vaccines` | Giriş yapmış kullanıcı | Hayvanın aşı geçmişi ve 365 gün içindeki yaklaşan/gecikmiş dozlar | 200, 401, 404 |
| GET | `/api/statistics` | Admin | Sistem istatistikleri | 200, 401, 403 |
| GET | `/api/statistics/services?from=&to=` | Admin | Hizmet bazında randevu sayısı ve ciro raporu (tarih aralığı isteğe bağlı) | 200, 400, 401, 403 |
| POST | `/api/auth/token` | Herkese açık | Bearer token alma (REST API ve MCP için) | 200, 400, 401 |

**Kimlik doğrulama:** Giriş gerektiren REST uç noktaları iki yöntemi de kabul eder (`[Authorize(AuthenticationSchemes = "Identity.Application,Identity.Bearer")]`):

- **Çerez:** `/Account/Login` sayfasından giriş yapıldıktan sonra uç noktalar aynı tarayıcıda `/swagger` arayüzünden denenebilir.
- **Bearer token:** `POST /api/auth/token` ile alınan `accessToken`, `Authorization: Bearer <TOKEN>` başlığında gönderilir. Mobil uygulama, Postman veya MCP sunucusu gibi tarayıcı dışı istemciler bu yöntemi kullanır.

Her iki yöntemde de kullanıcı kimliği oturumdan/token'dan okunur; sahiplik (IDOR) ve rol kontrolleri aynıdır. Örneğin üye token'ıyla `GET /api/pets/{başka üyenin hayvanı}` çağrısı `404`, `GET /api/statistics` çağrısı `403` döner.

**HTTP durum kodlarının anlamı:**

| Kod | Kullanım |
|---|---|
| `200 OK` | Başarılı okuma işlemi |
| `201 Created` | Randevu oluşturuldu; yanıtta oluşturulan kayıt ve `Location` başlığı bulunur |
| `400 Bad Request` | Doğrulama hatası (eksik alan, geçmiş tarih, çalışma saati dışı vb.) |
| `401 Unauthorized` | Giriş yapılmamış veya token geçersiz |
| `403 Forbidden` | Rol yetersiz (ör. Üye'nin istatistik uç noktasını çağırması) |
| `404 Not Found` | Kayıt yok veya kullanıcının kapsamında değil (IDOR) |
| `409 Conflict` | Seçilen saat dolu (randevu çakışması) |

**Örnek randevu oluşturma isteği** (üye oturumu veya üyenin Bearer token'ı ile):

```http
POST /api/appointments
Content-Type: application/json
Authorization: Bearer <TOKEN>

{
  "petId": 2003,
  "veterinarianId": 3,
  "serviceItemId": 4,
  "startTime": "2026-12-24T10:00:00",
  "notes": "İç-dış parazit kontrolü"
}
```

**Cevap** — bitiş saati hizmet süresinden (20 dk) hesaplanır, hizmetin o anki ücreti randevuya kaydedilir ve randevu `Beklemede` durumunda oluşur:

```http
HTTP/1.1 201 Created
Location: http://localhost:5098/api/appointments/1002
Content-Type: application/json; charset=utf-8

{
  "id": 1002,
  "petId": 2003,
  "petName": "Karamel",
  "veterinarianId": 3,
  "veterinarianName": "Dr. Zeynep Kaya",
  "clinicName": "Pati Veteriner Kliniği",
  "serviceItemId": 4,
  "serviceName": "İç-Dış Parazit Uygulaması",
  "startTime": "2026-12-24T10:00:00",
  "endTime": "2026-12-24T10:20:00",
  "durationMinutes": 20,
  "price": 400.00,
  "status": "Beklemede",
  "statusName": "Beklemede",
  "notes": "İç-dış parazit kontrolü",
  "cancellationReason": null,
  "diagnosis": null,
  "treatment": null
}
```

Aynı veterinere çakışan bir saat (ör. `10:10`) gönderildiğinde cevap `409 Conflict` olur ve `detail` alanında *"Veterinerin 24.12.2026 10:10-10:30 aralığında başka bir randevusu var."* açıklaması döner.

**Swagger arayüzü (`/swagger`):** Tüm uç noktalar açıklamalarıyla listelenir ve tarayıcıdan denenebilir.

![Swagger arayüzü](docs/screenshots/05-swagger.png)

**LINQ kullanımı:**

- Filtreler (`clinicId`, `serviceItemId`, `status`, `upcoming`, tarih aralığı) koşullu `Where` zincirleri ile sorguya yalnızca gerektiğinde eklenir ve tamamı veritabanı tarafında çalışır.
- `/api/statistics` uç noktası; durumlara göre randevu sayısı, türlere göre hayvan sayısı, en çok tercih edilen hizmetler ve veterinerler, tamamlanan randevu gelirleri gibi değerleri `GroupBy`, `Count`, `Sum` ve `OrderByDescending` sorgularıyla üretir.
- `/api/statistics/services?from=2026-12-01&to=2026-12-31` uç noktası randevuları tarih aralığına göre süzer, `ServiceItemId` ve hizmet adına göre gruplar; her hizmet için toplam, tamamlanan ve iptal edilen randevu sayısını ve tamamlanan randevuların saklanan ücretlerinin toplamını (ciro) hesaplayıp ciroya göre azalan sırada döner. Bitiş tarihi başlangıçtan önceyse `400` döner.
- `/api/pets/{id}/vaccines` uç noktası ve MCP `asi_takvimi` aracı aynı servis metodunu (`IVaccineService.GetMyVaccineHistoryAsync`) kullanır: aşı geçmişi `OrderByDescending` ile yeniden eskiye sıralanır, yaklaşan dozlar her (hayvan, aşı) çifti `GroupBy` ile gruplanıp en son uygulamadan hesaplanır.
- Okuma sorgularında `AsNoTracking()` ile gereksiz değişiklik takibi önlenir.
- Sonuçlar `Select` projeksiyonu ile doğrudan DTO'ya dönüştürülür; böylece yalnızca gerekli sütunlar veritabanından çekilir ve entity'ler dışarı açılmaz.

Koşullu filtreleme deseninin genel yapısı:

```csharp
var query = scopedAppointments;               // kullanıcının yetki kapsamı
if (filter.Status is not null)
    query = query.Where(a => a.Status == filter.Status);
if (filter.OnlyUpcoming)
    query = query.Where(a => a.StartTime >= DateTime.Now);
return await query.OrderBy(a => a.StartTime).AsNoTracking().ToListAsync();
```

---

## 9. MCP Sunucusu (`/mcp`)

Uygulama, [Model Context Protocol](https://modelcontextprotocol.io) C# SDK'sı (`ModelContextProtocol.AspNetCore`) ile `/mcp` adresinde **Streamable HTTP** tabanlı bir MCP sunucusu yayınlar. Claude Desktop, Claude Code veya MCP Inspector gibi istemciler bu adrese bağlanarak doğal dil ile randevu sorgulayabilir ve oluşturabilir.

### 9.1. Araçlar

| Araç | Açıklama | Veri Kapsamı |
|---|---|---|
| `klinikleri_listele` | Aktif klinikler ve çalışma saatleri | Genel |
| `hizmetleri_listele` | Hizmetler, süre ve ücret (isteğe bağlı `klinikId`) | Genel |
| `musait_veterinerleri_bul` | Gün ve hizmete göre müsait veterinerler ve boş saatleri | Genel |
| `uygun_saatler` | Seçilen gün ve hizmet için o gün boş olan hekimler ve saatleri (`hizmetId`, `tarih`; isteğe bağlı `veterinerId`) | Genel |
| `hayvanlarimi_listele` | Kullanıcının kendi hayvanları | Yalnızca kendi verisi |
| `randevularimi_listele` | Kendi randevuları (durum / yaklaşan filtresi) | Yalnızca kendi verisi |
| `randevu_olustur` | Kendi hayvanı için randevu oluşturur | Yalnızca kendi hayvanı |
| `randevu_iptal_et` | Saati gelmemiş kendi randevusunu iptal eder | Yalnızca kendi randevusu |
| `asi_takvimi` | Evcil hayvanın geçmiş aşıları (`history`: yapılmış tüm aşılar) ile yaklaşan ve gecikmiş dozları (`upcoming`: kalan gün sayısıyla). İsteğe bağlı `hayvanAdi` (örn. "Pamuk"), `hayvanId`, `gunSayisi` (varsayılan 365) | Yalnızca kendi hayvanları |

Tarihler `yyyy-MM-dd`, saatler `HH:mm` biçimindedir. Okuma araçları `ReadOnly`, iptal aracı ise `Destructive` olarak işaretlenmiştir; böylece istemciler değişiklik yapan araçlar için kullanıcıdan onay isteyebilir.

Önerilen kullanım sırası: `hayvanlarimi_listele` → `hizmetleri_listele` → `musait_veterinerleri_bul` veya `uygun_saatler` → `randevu_olustur`.

### 9.2. Güvenlik

- `/mcp` uç noktası yalnızca geçerli bir **Bearer token** ile çağrılabilir; token yoksa veya geçersizse `401` döner.
- Token `POST /api/auth/token` uç noktasından alınır; 8 saat geçerlidir ve ASP.NET Core Data Protection ile şifrelenir.
- Sunucu **stateless** modda çalışır: her MCP isteği kendi HTTP isteği, kendi `DbContext` örneği ve kendi kullanıcısıyla işlenir; kullanıcılar arasında veri karışmaz.
- Araçlar doğrudan veritabanına değil, MVC ve REST API'nin kullandığı **aynı servislere** gider. Bu sayede sahiplik kontrolü, çalışma saati kontrolü ve çakışma kuralı (`YeniBaşlangıç < MevcutBitiş && YeniBitiş > MevcutBaşlangıç`) her üç katmanda da aynıdır.
- Başka bir kullanıcının hayvan veya randevu kimliği verilirse kayıt hiç yokmuş gibi "Bulunamadı" hatası döner (IDOR koruması).

### 9.3. Bağlantı

**1. Erişim belirteci (token) alma.** Belirteç 8 saat geçerlidir.

```bash
curl -X POST http://localhost:5098/api/auth/token \
  -H "Content-Type: application/json" \
  -d '{"email":"uye@ornek.com","password":"Sifre123!"}'
```

PowerShell:

```powershell
$body = @{ email = "uye@ornek.com"; password = "Sifre123!" } | ConvertTo-Json
(Invoke-RestMethod -Method Post -Uri http://localhost:5098/api/auth/token -ContentType "application/json" -Body $body).accessToken
```

Cevaptaki `accessToken` değeri aşağıdaki yapılandırmalarda `<TOKEN>` yerine yazılır.

**2. Claude Code:**

```bash
claude mcp add --transport http veteriner-klinik http://localhost:5098/mcp \
  --header "Authorization: Bearer <TOKEN>"
```

**3. Claude Desktop.** Claude Desktop yerel yapılandırmada stdio sunucularını çalıştırdığı için uzak HTTP sunucusuna [`mcp-remote`](https://www.npmjs.com/package/mcp-remote) köprüsüyle bağlanılır (Node.js gerekir). Ayarlar → Geliştirici → *Yapılandırmayı Düzenle* ile açılan `claude_desktop_config.json` dosyasına aşağıdaki tanım eklenir:

- Windows: `%APPDATA%\Claude\claude_desktop_config.json`
- macOS: `~/Library/Application Support/Claude/claude_desktop_config.json`

```json
{
  "mcpServers": {
    "veteriner-klinik": {
      "command": "npx",
      "args": [
        "-y",
        "mcp-remote",
        "http://localhost:5098/mcp",
        "--allow-http",
        "--header",
        "Authorization:${AUTH_HEADER}"
      ],
      "env": {
        "AUTH_HEADER": "Bearer <TOKEN>"
      }
    }
  }
}
```

Dosya kaydedilip Claude Desktop yeniden başlatılır. Örnek istekler: *"Pamuk'un bir sonraki aşısı ne zaman?"*, *"Yarın için genel muayeneye müsait veterinerleri göster ve Boncuk için 10:00'a randevu al."*

> `Authorization:${AUTH_HEADER}` yazımı, Windows'ta argümandaki boşluğun bölünmesini önlemek içindir. Uygulama HTTPS profilinde çalışıyorsa adres `https://localhost:7277/mcp` olur; Node.js'in geliştirme sertifikasına güvenmesi için `env` içine `"NODE_OPTIONS": "--use-system-ca"` eklenir ve `dotnet dev-certs https --trust` komutu çalıştırılır.

**4. MCP Inspector ile test:**

```bash
npx @modelcontextprotocol/inspector
```

*Add Servers → Add manually* ile Transport olarak **streamable-http**, URL olarak `http://localhost:5098/mcp` girilir. Sunucu kartındaki *Settings → Custom Headers* bölümüne `Authorization` anahtarı ve `Bearer <TOKEN>` değeri eklenir, ardından karttaki bağlantı anahtarı açılır ve **Tools** sekmesine geçilir. (Inspector'ın eski 0.x sürümlerinde aynı başlık bağlantı ekranındaki *Authentication* bölümünden eklenir.)

### 9.4. MCP İstemcisinden Örnek Çağrı

Aşağıdaki ekran görüntüsü, MCP Inspector (v2.13) ile örnek üye hesabından alınan token kullanılarak `/mcp` uç noktasına bağlanıldıktan sonra alınmıştır. Solda sunucunun yayınladığı **9 araç** Türkçe başlıklarıyla listelenmekte, ortada `asi_takvimi` aracının `hayvanAdi = "Pamuk"` parametresiyle çağrılmasının sonucu (Pamuk'un yapılmış aşıları `history`, sıradaki dozları ve kalan gün sayıları `upcoming` altında), sağdaki *Protocol* panelinde ise gönderilen `tools/call` isteği ve parametreleri görülmektedir. Hayvan adı Türkçe kurallarına göre büyük/küçük harf duyarsız olarak (ör. "pamuk" = "Pamuk") yalnızca token sahibinin hayvanları içinde aranır; başka bir kullanıcının hayvan adı veya kimliği verildiğinde *"Bulunamadı"* hatası alınır. Güvenlik nedeniyle token değeri ekran görüntüsünde yer almaz.

![MCP Inspector ile araç listesi ve asi_takvimi çağrısı](docs/screenshots/06-mcp-istemci.png)

Aynı istemciden `randevu_olustur` aracı dolu bir saat için çağrıldığında randevu oluşturulmaz ve neden açıklanır: *"Çakışma: Veterinerin 21.12.2026 10:15-10:45 aralığında başka bir randevusu var. Lütfen başka bir saat seçiniz."*

---

## 10. Kurulum ve Çalıştırma

### 10.1. Gereksinimler

- .NET 10 SDK
- SQL Server LocalDB (Visual Studio ile birlikte gelir) veya erişilebilir bir SQL Server örneği
- (İsteğe bağlı) MCP istemcileri için Node.js

### 10.2. Adımlar

Komutlar PowerShell ve Bash'te aynı şekilde çalışır.

```powershell
# 1. Depoyu klonlayın
git clone https://github.com/ismailalpakwork-ops/VeterinerKlinikSistemi.git
cd VeterinerKlinikSistemi

# 2. Bağlantı dizesini User Secrets ile tanımlayın
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=(localdb)\MSSQLLocalDB;Database=VeterinerKlinikDb;Trusted_Connection=True;TrustServerCertificate=True"

# 3. Uygulamayı çalıştırın
dotnet run --launch-profile http
```

Uygulama `http://localhost:5098` adresinde açılır (`https` profili ile `https://localhost:7277`).

İlk çalıştırmada bekleyen Migration'lar otomatik olarak uygulanır; roller, yönetici hesabı ve örnek veriler (1 klinik, 6 hizmet, 3 veteriner ve çalışma saatleri) oluşturulur. Başlangıç verisi "yoksa ekle" mantığıyla çalıştığı için uygulamanın tekrar başlatılması güvenlidir.

Visual Studio kullanılıyorsa proje açılıp *Manage User Secrets* menüsünden aynı bağlantı dizesi eklenebilir ve uygulama `http` profiliyle başlatılabilir.

### 10.3. Giriş Bilgileri

| Rol | E-posta | Şifre |
|---|---|---|
| **Admin** | `b241200062@sakarya.edu.tr` | `sau` |
| Veteriner (örnek) | `ayse.yilmaz@patiklinik.com` | `sau` |
| Üye | `/Account/Register` sayfasından kayıt olunur | — |

### 10.4. Önemli Adresler

| Adres | Açıklama |
|---|---|
| `/` | Ana sayfa |
| `/Account/Login` | Giriş |
| `/Account/Register` | Üye kaydı |
| `/Admin` | Yönetici paneli |
| `/Admin/Appointments` | Tüm randevuların yönetimi |
| `/Admin/Vaccines` | Aşı kayıtlarının yönetimi |
| `/Veteriner` | Veteriner paneli |
| `/Veteriner/Vaccines` | Veterinerin aşı kaydı ekranı |
| `/Uye` | Üye paneli |
| `/swagger` | REST API deneme arayüzü (Development) |
| `/openapi/v1.json` | OpenAPI belgesi (Development) |
| `/mcp` | MCP sunucusu (Bearer token gerekir) |

### 10.5. Sık Karşılaşılan Sorunlar

| Sorun | Çözüm |
|---|---|
| `'DefaultConnection' bulunamadı` hatası | Bağlantı dizesi User Secrets'a eklenmemiştir; 10.2'deki 2. adım uygulanmalıdır. |
| LocalDB'ye bağlanılamıyor | `sqllocaldb start MSSQLLocalDB` komutu ile örnek başlatılmalıdır. |
| `/swagger` açılmıyor | Swagger yalnızca `Development` ortamında etkindir; `ASPNETCORE_ENVIRONMENT=Development` olmalıdır. |
| MCP istemcisi `401` alıyor | Token süresi dolmuş (8 saat) veya başlık hatalı yazılmıştır; yeni token alınmalıdır. |

---

## 11. Test Senaryoları

Uygulama aşağıdaki senaryolarla elle (tarayıcı, Swagger ve MCP Inspector üzerinden) test edilmiştir:

| No | Senaryo | Beklenen Sonuç |
|---|---|---|
| T-1 | Admin bilgileriyle giriş | Yönetici paneline yönlendirme |
| T-2 | Üye hesabıyla `/Admin` adresine gitme | Erişim engellendi sayfası |
| T-3 | Üye B'nin, Üye A'ya ait hayvan kimliğini URL'ye yazması | "Bulunamadı" (404) |
| T-4 | Dolu bir saate ikinci randevu alma | Çakışma hatası (API'de `409`) |
| T-5 | Önceki randevunun bitiş saatinde yeni randevu alma | Randevu oluşturulur (uçlar değiyor) |
| T-6 | Veterinerin çalışma saati dışında randevu alma | Doğrulama hatası (API'de `400`) |
| T-7 | Geçmiş bir tarihe veya 90 günden sonrasına randevu alma | Doğrulama hatası |
| T-8 | Randevuyu iptal edip aynı saati yeniden alma | Saat yeniden boşalır, randevu oluşturulur |
| T-9 | Saati gelmemiş randevuyu "Tamamlandı" yapma | Reddedilir |
| T-10 | 5 kez hatalı şifre ile giriş | Hesap 5 dakika kilitlenir |
| T-11 | Giriş yapmadan `GET /api/appointments` | `401` (yönlendirme yok) |
| T-12 | Üye ile `GET /api/statistics` | `403` |
| T-13 | Token olmadan `/mcp` çağrısı | `401` |
| T-14 | MCP `randevu_iptal_et` aracına başkasının randevu kimliğini verme | "Bulunamadı" hatası |
| T-15 | Anti-Forgery token'ı olmayan POST isteği | `400` ile reddedilir |
| T-16 | Veteriner, kliniğinde randevusu olan hastaya aşı kaydı ekler | Kayıt eklenir; uygulayan veteriner otomatik olarak kendisi olur, üyenin aşı takviminde görünür |
| T-17 | Gelecek tarihli uygulama veya uygulama tarihinden önceki sonraki doz ile aşı kaydı | Doğrulama hatası |
| T-18 | Veteriner, başka bir hekimin girdiği aşı kaydının `/Veteriner/Vaccines/Edit/{id}` adresini açar | "Bulunamadı" (404) |
| T-19 | Admin herhangi bir aşı kaydını düzenler ve siler | İşlem başarılı; takvim güncellenir |
| T-20 | Üye panelinde aşı kayıtları | Yalnızca görüntülenir; ekleme/düzenleme/silme seçeneği yoktur |
| T-21 | Üye, randevu ve aşı kaydı olan hayvanını silmek ister | Onay ekranında bağlı kayıt sayılarıyla uyarı gösterilir; onaylanınca hayvan ve bağlı kayıtlar silinir |
| T-22 | Üye, ileri tarihli aktif randevusu olan hayvanını silmek ister | Silme engellenir, önce randevuyu iptal etmesi istenir |
| T-23 | Üye B, Üye A'nın hayvanı için `/Uye/Pets/Delete/{id}` adresini açar veya POST gönderir | "Bulunamadı" (404), kayıt silinmez |
| T-24 | Admin, randevuları durum ve tarih aralığına göre filtreler | Yalnızca kriterlere uyan randevular listelenir |
| T-25 | Admin, bekleyen randevuyu onaylar; saati gelen onaylı randevuyu tamamlar | Durumlar `Onaylandı` ve `Tamamlandı` olur |
| T-26 | Admin, gerekçe yazmadan randevu iptal etmeye çalışır | İşlem reddedilir, gerekçe zorunlu uyarısı verilir |
| T-27 | Admin, randevuyu onay ekranından geçerek siler | Randevu kalıcı olarak silinir |
| T-28 | Admin, veterinere birden fazla uzmanlık alanı seçer | Listede ve detayda her alan ayrı rozet olarak görünür |
| T-29 | Admin hiç uzmanlık alanı seçmeden kaydeder; ardından on alanın tamamını seçer | İlkinde "En az bir uzmanlık alanı seçiniz." hatası; ikincisinde kayıt başarılı |
| T-30 | Admin, onaylı bir randevunun saatini boş bir saate taşır | Randevu güncellenir ve yeniden `Beklemede` olur |
| T-31 | Admin, randevuyu aynı veterinerin dolu saatine veya çalışma saati dışına taşımaya çalışır | Çakışma / çalışma saati hatası; kayıt değişmez |
| T-32 | Admin, tamamlanmış randevunun düzenleme adresini açar | Düzenleme engellenir, uyarı gösterilir |
| T-33 | Admin, hizmet ücretini değiştirir | Mevcut randevuların ücreti ve ciro raporu değişmez; yeni randevular yeni ücretle oluşur |
| T-34 | Üye token'ı ile `GET /api/pets`, başka üyenin hayvanı için `GET /api/pets/{id}/vaccines` | İlki yalnızca kendi hayvanlarını döner; ikincisi `404` |
| T-35 | Admin `GET /api/statistics/services?from=2026-12-31&to=2026-12-01` | `400` (bitiş başlangıçtan önce) |
| T-36 | MCP `asi_takvimi` aracına başka üyenin hayvan adı verilir | "Bulunamadı" hatası |
| T-37 | MCP `asi_takvimi` aracı `hayvanAdi = "Pamuk"` ile çağrılır | Yalnızca Pamuk'un aşı geçmişi ve yaklaşan dozları döner |
| T-38 | MCP `uygun_saatler` aracı yalnızca `hizmetId` ve `tarih` ile çağrılır; ardından `veterinerId` eklenir | İlkinde o gün boş olan tüm hekimler ve saatleri, ikincisinde yalnızca o hekim döner; geçmiş tarih hata verir |

---

## 12. Geliştirme Süreci

Proje, her biri ayrı bir günde ve anlamlı bir Git commit'i ile tamamlanan aşamalar halinde geliştirilmiştir:

| Tarih | Aşama |
|---|---|
| 07.12.2026 | Proje iskeleti oluşturuldu; .NET 10'a yükseltildi, EF Core, Identity ve MCP paketleri eklendi, user-secrets yapılandırıldı |
| 08.12.2026 | Veritabanı varlıkları, `ApplicationDbContext` ve ilk Migration |
| 09.12.2026 | Identity kurulumu, roller, başlangıç verisi, giriş ve kayıt ekranları |
| 10.12.2026 | Service katmanı, iş kuralları ve randevu çakışma algoritması |
| 11.12.2026 | Admin paneli: klinik, hizmet, veteriner ve müsaitlik yönetimi |
| 12.12.2026 | Veteriner paneli: randevu onay/ret ve muayene kaydı |
| 13.12.2026 | Üye paneli: evcil hayvan yönetimi ve randevu alma |
| 14.12.2026 | REST API, müsait veteriner araması, istatistikler ve Swagger |
| 15.12.2026 | MCP sunucusu ve araçları; proje yapısının düzenlenmesi |
| 18.12.2026 | Proje raporunun hazırlanması; aşı kaydı CRUD, evcil hayvan silme, yönetici randevu yönetimi ve çoklu uzmanlık alanı; randevu ücretinin saklanması, yönetici randevu düzenleme, hayvan ve aşı geçmişi API'si, REST API'de Bearer token desteği, hizmet bazında ciro raporu; `uygun_saatler` ve `asi_takvimi` MCP araçlarının ödevde tarif edilen parametrelerle (`hizmetId`, `tarih`; `hayvanAdi`) geçmiş ve yaklaşan aşıları döndürecek şekilde düzenlenmesi |

---

## 13. Kısıtlar ve Geliştirme Önerileri

**Mevcut kısıtlar:**

- Randevu hatırlatması için e-posta veya SMS bildirimi bulunmamaktadır.
- Zaman bilgisi tek saat dilimi (Türkiye saati) varsayımıyla tutulmaktadır.
- Ödev gereği yönetici şifresi (`sau`) kısa tutulduğu için Identity şifre kuralları gevşek yapılandırılmış, güçlü şifre kuralı yalnızca üye kaydında uygulanmıştır.
- Otomatik birim/entegrasyon testleri yerine elle test senaryoları uygulanmıştır.
- Çoklu uzmanlık alanları ayrı bir tabloda değil, virgülle ayrılmış metin olarak `Specialization` sütununda tutulduğu için uzmanlık alanına göre filtreleme metin araması ile yapılabilir.

**Geliştirme önerileri:**

- Randevu ve aşı tarihleri için e-posta/SMS hatırlatma servisi,
- Servis katmanı için xUnit ile birim testleri ve çakışma algoritması için eş zamanlılık testleri,
- Muayene kayıtlarına dosya (tahlil, röntgen) ekleme,
- Uzmanlık alanlarının ayrı bir `Specialization` tablosu ve çoka çok ilişki ile normalize edilmesi,
- Çoklu klinik ve çoklu saat dilimi desteğinin genişletilmesi,
- Uygulamanın bir bulut ortamına (ör. Azure App Service + Azure SQL) taşınması.

---

## 14. Sonuç

Bu projede ASP.NET Core MVC ile rol bazlı, katmanlı ve güvenli bir veteriner kliniği randevu sistemi geliştirilmiştir. İş kurallarının tek bir Service katmanında toplanması, aynı kuralların web arayüzü, REST API ve MCP sunucusu tarafından tutarlı şekilde uygulanmasını sağlamıştır. Randevu çakışmaları hem algoritma düzeyinde hem de transaction izolasyonu ile önlenmiş; IDOR, CSRF ve gizli bilgi sızıntısı gibi yaygın güvenlik riskleri için gerekli önlemler alınmıştır.

Proje süresince Code First veritabanı tasarımı, Identity ile rol yönetimi, LINQ ile sorgu oluşturma, REST API tasarımı ve MCP protokolü gibi konularda uygulamalı deneyim kazanılmıştır. Ortaya çıkan yapı, yeni bir istemci türü eklendiğinde iş kurallarının yeniden yazılmasını gerektirmeyecek biçimde genişletilebilir durumdadır.

---

## 15. Kaynakça

1. Microsoft, *ASP.NET Core documentation*, https://learn.microsoft.com/aspnet/core
2. Microsoft, *Entity Framework Core documentation*, https://learn.microsoft.com/ef/core
3. Microsoft, *Introduction to Identity on ASP.NET Core*, https://learn.microsoft.com/aspnet/core/security/authentication/identity
4. Microsoft, *Safe storage of app secrets in development in ASP.NET Core*, https://learn.microsoft.com/aspnet/core/security/app-secrets
5. Microsoft, *Prevent Cross-Site Request Forgery (XSRF/CSRF) attacks in ASP.NET Core*, https://learn.microsoft.com/aspnet/core/security/anti-request-forgery
6. Model Context Protocol, *Specification*, https://modelcontextprotocol.io
7. Model Context Protocol, *C# SDK*, https://github.com/modelcontextprotocol/csharp-sdk
8. OWASP, *Insecure Direct Object Reference Prevention Cheat Sheet*, https://cheatsheetseries.owasp.org
9. Bootstrap, *Bootstrap 5 documentation*, https://getbootstrap.com/docs/5.3
