# PatiVet — Veteriner Kliniği Randevu ve Hasta Takip Sistemi

| Bilgi | Değer |
| --- | --- |
| **Proje Başlığı** | PatiVet — Veteriner Kliniği Randevu ve Hasta Takip Sistemi |
| **Öğrenci Numarası** | `B241210060` |
| **Adı Soyadı** | Abdülsamet Akan |
| **Ders Grubu** | 1. Öğretim - A Grubu (`1.öğr-A`) |
| **GitHub Deposu** | https://github.com/sametakan29/vetRandevuSistemi |

---

## 1. Proje Tanıtımı ve Mimari

**PatiVet**, Sakarya Üniversitesi **Web Programlama** dersi kapsamında geliştirilmiş; çoklu klinik desteği, veteriner hekim çalışma saati/uzmanlık yönetimi, evcil hayvan muayene ve aşı geçmişi takibi, süre duyarlı randevu çakışma kontrolü, LINQ tabanlı REST API raporlama ve **MCP (Model Context Protocol)** sunucusu içeren bir **ASP.NET Core MVC (.NET 10 LTS)** uygulamasıdır.

### Katmanlı ve Ortak Servis Mimarisi

MVC controller'ları, REST API controller'ları ve MCP Server araçları **aynı iş mantığı servis katmanını** (`Services/Interfaces/*`, `Services/Implementations/*`) paylaşır. Servis katmanında hiçbir `HttpContext` veya MVC bağımlılığı yoktur; böylece randevu çakışma hesabı, çalışma saati doğrulaması, aşı takvimi ve IDOR kontrolleri tek merkezde uygulanır.

- **MVC Katmanı (`Controllers/`, `Views/`):** Bootstrap 5 tabanlı Responsive arayüz, istemci (`jQuery Validation`) + sunucu doğrulaması, rol bazlı erişim ve Anti-Forgery koruması.
- **REST API Katmanı (`Controllers/Api/`):** Yalnızca DTO (`record`) döndüren, LINQ ile filtreleme/gruplama yapan ve doğru HTTP durum kodları (`200`, `201`, `400`, `401`, `403`, `404`) kullanan servisler.
- **MCP Sunucu Katmanı (`Mcp/`):** `ModelContextProtocol.AspNetCore` ile `/mcp` Streamable HTTP ucu; `Authorization: Bearer <token>` veya `X-API-Key: <token>` başlığıyla kullanıcı bazlı kimlik doğrulama ve 6 MCP aracı (biri veri yazan `randevu_olustur`).

---

## 2. Kullanılan Teknolojiler

- **Backend:** ASP.NET Core MVC & Web API (.NET 10 LTS), C#
- **Veritabanı & ORM:** PostgreSQL 18, Entity Framework Core 10 (Code First + Migrations, LINQ, `Npgsql.EntityFrameworkCore.PostgreSQL`)
- **Kimlik Doğrulama & Yetkilendirme:** ASP.NET Core Identity (3 rol: `Admin`, `Vet`, `Member`) + Kullanıcı Bazlı MCP API Anahtarı (`AspNetUserTokens`)
- **MCP Sunucusu:** `ModelContextProtocol.AspNetCore` (`2.4.0`) — Streamable HTTP (`/mcp`)
- **Front-End:** Razor Views, Bootstrap 5, HTML5, CSS3, JavaScript (`fetch`), jQuery & jQuery Unobtrusive Validation

---

## 3. Veritabanı Modeli (ER Diyagramı)

```mermaid
erDiagram
    ApplicationUser ||--o| Veterinarian : "1-to-1 (Vet hesabi)"
    ApplicationUser ||--o{ Pet : "sahibi (OwnerId)"
    Clinic ||--o{ ClinicServiceItem : "hizmet sunar"
    Clinic ||--o{ Veterinarian : "hekim calistirir"
    Clinic ||--o{ Appointment : "randevu barindirir"
    Veterinarian ||--o{ VeterinarianService : "verebilir"
    ClinicServiceItem ||--o{ VeterinarianService : "eslesir"
    Veterinarian ||--o{ VetAvailability : "haftalik musaitlik"
    Veterinarian ||--o{ Appointment : "atanir"
    Pet ||--o{ VaccinationRecord : "asi gecmisi"
    Pet ||--o{ Appointment : "randevu alir"
    ClinicServiceItem ||--o{ Appointment : "hizmet secimi"

    ApplicationUser {
        string Id PK
        string Email
        string FullName
        datetime CreatedAtUtc
    }

    Clinic {
        int Id PK
        string Name
        string Address
        string Phone
        time OpeningTime
        time ClosingTime
        bool IsActive
    }

    ClinicServiceItem {
        int Id PK
        int ClinicId FK
        string Name
        string Description
        int DurationMinutes
        decimal Price
        bool IsActive
    }

    Veterinarian {
        int Id PK
        int ClinicId FK
        string UserId FK
        string FullName
        string Specialties
        string Bio
        bool IsActive
    }

    VeterinarianService {
        int VeterinarianId PK, FK
        int ClinicServiceItemId PK, FK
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
        string OwnerId FK
        string Name
        string Species
        string Breed
        date BirthDate
        decimal WeightKg
        string PhotoPath
        bool IsActive
    }

    VaccinationRecord {
        int Id PK
        int PetId FK
        string VaccineName
        date AdministeredDate
        date NextDueDate
        string Notes
        bool IsActive
    }

    Appointment {
        int Id PK
        int ClinicId FK
        int PetId FK
        int VeterinarianId FK
        int ClinicServiceItemId FK
        date AppointmentDate
        time StartTime
        time EndTime
        int DurationMinutes
        decimal Price
        int Status
        string OwnerNotes
        string ExaminationNotes
        string DecisionReason
    }
```

### Temel Veritabanı Kısıtları ve Tasarım Kararları
- **Parasal Hassasiyet:** Tüm ücret alanları (`ClinicServiceItem.Price`, `Appointment.Price`) `decimal(18,2)`, evcil hayvan kilosu (`Pet.WeightKg`) `decimal(6,2)` olarak tanımlıdır.
- **Check Constraint'ler:** PostgreSQL düzeyinde `"DurationMinutes" >= 5`, `"WeightKg" > 0`, `"EndTime" > "StartTime"` ve `"NextDueDate" IS NULL OR "NextDueDate" > "AdministeredDate"` kısıtları mevcuttur.
- **Soft Delete & Referans Bütünlüğü:** Temel varlıklarda fiziksel silme yerine `IsActive = false` ve `DeleteBehavior.Restrict` kullanılır; pasife alınan veterinerin Identity hesabı da kilitlenir (`LockoutEnd = MaxValue`).
- **Snapshot Fiyat/Süre:** Randevu oluşturulduğu andaki hizmet süresi ve ücreti `Appointment` kaydına sabitlenir; katalog sonradan değişse bile geçmiş ciro raporları etkilenmez.

---

## 4. Kurulum ve Çalıştırma

Güvenlik gereği bağlantı dizesi parolası depoda tutulmamaktadır; yerel geliştirme için **.NET User Secrets** (veya ortam değişkeni) kullanılır.

1. **PostgreSQL** servisinin çalıştığından emin olun.
2. Proje dizininde kendi PostgreSQL bağlantı dizenizi `dotnet user-secrets` ile tanımlayın:
   ```powershell
   dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=VetRandevuDb;Username=postgres;Password=<SIFRENIZ>"
   ```
3. Uygulamayı başlatın (ilk açılışta `DbInitializer` tüm EF Core migration'larını otomatik uygular ve örnek verileri oluşturur):
   ```powershell
   dotnet run
   ```
4. Tarayıcıdan erişin:
   - HTTP: `http://localhost:5043`
   - HTTPS: `https://localhost:7191`

---

## 5. Roller, Yetkilendirme ve Hazır Test Hesapları

Sistemde **3 rol** (`Admin`, `Vet`, `Member`) tanımlıdır. Tüm kritik GET/POST uçlarında ve API/MCP servislerinde sahiplik (IDOR) doğrulaması uygulanır; bir üye adres çubuğundan ID değiştirerek başka üyenin hayvanını, aşı kaydını veya randevusunu görüntüleyemez (`403 Forbidden`).

Tüm hazır test hesaplarının şifresi: **`sau`**

| Rol | E-posta | Varsayılan MCP Token (Dev Seed) | Yetki Kapsamı |
| --- | --- | --- | --- |
| **Admin** | `b241210060@sakarya.edu.tr` | `pativet-admin-mcp-token-2026` | Klinik/Hizmet/Veteriner/Hasta/Aşı/Randevu tam yönetim + Admin Paneli + Ciro Raporu API |
| **Vet** | `vet1@pativet.com` | `/Account/McpAccess` üzerinden üretilir | Vet. Hek. Ayşe Demir — kendi çalışma saatleri, kendi randevularını onay/red, muayene notu, aşı kaydı |
| **Vet** | `vet2@pativet.com` | `/Account/McpAccess` üzerinden üretilir | Vet. Hek. Mehmet Kaya (Merkez Kliniği) |
| **Vet** | `vet3@pativet.com` | `/Account/McpAccess` üzerinden üretilir | Vet. Hek. Zeynep Aydın (Adapazarı Kliniği) |
| **Member** | `uye1@pativet.com` | `pativet-uye1-mcp-token-2026` | Ahmet Yılmaz — kendi hayvanları (`Pamuk`, `Karabaş`), aşı takibi, randevu alma/iptal |
| **Member** | `uye2@pativet.com` | `pativet-uye2-mcp-token-2026` | Elif Kaya — kendi hayvanı (`Boncuk`) |

> Oturum açan her kullanıcı üst menüdeki **MCP Anahtarı** (`/Account/McpAccess`) sayfasından kendi kişisel API anahtarını kopyalayabilir veya tek tıkla yenileyebilir.

---

## 6. REST API Uç Noktaları ve Örnek İstek / Cevaplar

Tüm REST API controller'ları `Controllers/Api/` altında yer alır, Entity yerine DTO (`record`) döndürür ve `/api/*` isteklerinde yetkisiz durumda 302 yönlendirme yerine gerçek `401` / `403` durum kodları döner.

| Metot | Uç Nokta | Yetki | Durum Kodları | Açıklama |
| --- | --- | --- | --- | --- |
| `GET` | `/api/clinics` & `/api/clinics/{id}` | Herkese Açık | `200`, `400`, `404` | Aktif klinikleri listeler / detay getirir |
| `POST` | `/api/clinics` | `Admin` | `201`, `400`, `401`, `403` | Yeni klinik oluşturur |
| `GET` | `/api/services?clinicId=` | Herkese Açık | `200`, `400`, `404` | Klinik hizmetlerini LINQ ile filtreler |
| `GET` | `/api/veterinarians?clinicId=&serviceId=&specialty=` | Herkese Açık | `200`, `400`, `404` | Uzmanlık (`EF.Functions.ILike`), klinik ve hizmete göre hekimleri listeler |
| `GET` | `/api/appointments/available-vets?serviceId=&date=yyyy-MM-dd` | Herkese Açık | `200`, `400`, `404` | Seçilen hizmet ve tarih için uygun hekimleri ve boş saat aralıklarını hesaplar |
| `GET` | `/api/appointments` & `/api/appointments/{id}` | Giriş Gerekli | `200`, `400`, `401`, `403`, `404` | Rol kapsamlı ve IDOR korumalı randevu sorgulama |
| `GET` | `/api/pets/{petId}/vaccinations` & `/upcoming` | Giriş Gerekli | `200`, `400`, `401`, `403`, `404` | Evcil hayvanın aşı geçmişi ve yaklaşan aşıları |
| `GET` | `/api/reports/service-revenue?clinicId=&fromDate=&toDate=` | `Admin` | `200`, `400`, `401`, `403` | Hizmet türüne göre LINQ `GroupBy` randevu sayısı ve ciro raporu |

### Örnek REST API İsteği 1 — Uygun Hekim ve Müsait Saatler

**İstek:**
```http
GET http://localhost:5043/api/appointments/available-vets?serviceId=1&date=2026-12-21 HTTP/1.1
Accept: application/json
```

**Cevap (`200 OK`):**
```json
{
  "serviceId": 1,
  "serviceName": "Genel Muayene",
  "durationMinutes": 30,
  "price": 600.00,
  "clinicId": 1,
  "clinicName": "PatiVet Merkez Kliniği",
  "date": "2026-12-21",
  "veterinarians": [
    {
      "veterinarianId": 1,
      "veterinarianName": "Vet. Hek. Ayşe Demir",
      "specialties": "Küçük Hayvan, Cerrahi",
      "clinicId": 1,
      "clinicName": "PatiVet Merkez Kliniği",
      "availableSlots": [
        { "startTime": "09:00", "endTime": "09:30" },
        { "startTime": "09:30", "endTime": "10:00" },
        { "startTime": "10:00", "endTime": "10:30" }
      ]
    }
  ]
}
```

### Örnek REST API İsteği 2 — Hizmet Bazlı Ciro Raporu (`Admin`)

**İstek:**
```http
GET http://localhost:5043/api/reports/service-revenue?clinicId=1 HTTP/1.1
Accept: application/json
```

**Cevap (`200 OK`):**
```json
{
  "clinicId": 1,
  "fromDate": null,
  "toDate": null,
  "totalAppointments": 2,
  "pendingAppointments": 0,
  "approvedAppointments": 1,
  "completedAppointments": 1,
  "totalRealizedRevenue": 600.00,
  "totalExpectedRevenue": 1050.00,
  "items": [
    {
      "serviceId": 1,
      "serviceName": "Genel Muayene",
      "clinicName": "PatiVet Merkez Kliniği",
      "totalAppointments": 1,
      "pendingAppointments": 0,
      "approvedAppointments": 0,
      "completedAppointments": 1,
      "realizedRevenue": 600.00,
      "expectedRevenue": 600.00
    },
    {
      "serviceId": 2,
      "serviceName": "Aşı Uygulaması",
      "clinicName": "PatiVet Merkez Kliniği",
      "totalAppointments": 1,
      "pendingAppointments": 0,
      "approvedAppointments": 1,
      "completedAppointments": 0,
      "realizedRevenue": 0.00,
      "expectedRevenue": 450.00
    }
  ]
}
```

---

## 7. MCP Sunucusu (`/mcp`) ve Yapay Zekâ Araçları

Uygulama `ModelContextProtocol.AspNetCore` paketini kullanarak `http://localhost:5043/mcp` adresinde Streamable HTTP MCP sunucusu yayınlar.

| Araç Adı | Tür / Yetki | Paylaşılan Servis | Açıklama |
| --- | --- | --- | --- |
| `klinikleri_listele` | Okuma (Herkese Açık) | `IClinicService` | Aktif veteriner kliniklerini ve çalışma saatlerini listeler |
| `hizmetleri_listele` | Okuma (Herkese Açık) | `IServiceCatalogService` | Aktif hizmetleri (ID, süre, ücret) listeler |
| `uygun_saatler` | Okuma (Herkese Açık) | `IAppointmentService` | `hizmetId` ve `tarih` (`yyyy-MM-dd`) için müsait hekimleri ve boş saatleri döndürür |
| `evcil_hayvanlarim` | Okuma (`[Authorize]`) | `IPetService` | Yalnızca oturum açmış kullanıcının aktif evcil hayvanlarını listeler |
| `asi_takvimi` | Okuma (`[Authorize]`) | `IVaccinationService` | Kullanıcının belirttiği hayvanın (`hayvanAdi`) geçmiş ve yaklaşan aşılarını döndürür |
| `randevu_olustur` | **Veri Yazan (`[Authorize]`)** | `IPetService` + `IAppointmentService` | Kullanıcının kendi hayvanı için `Bekliyor` durumunda randevu oluşturur; çakışma/mesai dışı varsa nedenini açıklar |

### MCP Inspector ile Test Adımları

```powershell
npx -y @modelcontextprotocol/inspector
```

1. **Transport Type:** `Streamable HTTP` — **URL:** `http://localhost:5043/mcp`
2. **Server Settings -> Custom Headers:** `Authorization` = `Bearer pativet-uye1-mcp-token-2026`
3. **Connect** -> **Tools** sekmesinde 6 aracın tamamı listelenir. `asi_takvimi` (`hayvanAdi: "Pamuk"`), `uygun_saatler` ve `randevu_olustur` araçları doğrudan çalıştırılabilir.

---

## 8. Ekran Görüntüleri

### Admin Görünümü — Tüm Randevular ve Durum Akışı (`b241210060@sakarya.edu.tr`)
![Admin Tüm Randevular](docs/screenshots/admin-randevu-paneli.png)

### Veteriner Hekim Görünümü — Yalnızca Kendi Randevuları (`vet1@pativet.com`)
![Veteriner Randevuları](docs/screenshots/veteriner-randevular.png)

### Evcil Hayvan Detay ve Aşı Takvimi (`Pamuk`)
![Pamuk Detay ve Aşı Takvimi](docs/screenshots/hayvan-menusu-pamuk.png)

### MCP Inspector — Yetkilendirilmiş Kullanıcıyla 6 MCP Aracı (`http://localhost:5043/mcp`)
![MCP Inspector Araç Listesi](docs/screenshots/mcp-inspector-tools.png)
