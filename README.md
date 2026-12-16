# PatiVet — Veteriner Kliniği Randevu ve Hasta Takip Sistemi

Sakarya Üniversitesi **Web Programlama** dersi kapsamında geliştirilmiş, **ASP.NET Core MVC (.NET 10)**, **PostgreSQL**, **EF Core (Code First)**, **ASP.NET Core Identity**, **REST API** ve **MCP Server (`ModelContextProtocol.AspNetCore`)** tabanlı çoklu klinik destekli veteriner randevu ve hasta takip uygulamasıdır.

## Öne Çıkan Özellikler

- **Ortak Servis Katmanı:** MVC controller'ları, REST API controller'ları ve MCP Server araçları aynı iş mantığı servislerini (`Services/Interfaces/*`, `Services/Implementations/*`) paylaşır; servis katmanında `HttpContext` veya MVC bağımlılığı yoktur.
- **Rol Tabanlı Yetkilendirme & IDOR Koruması:** `Admin`, `Vet` (Veteriner) ve `Member` (Üye) rolleri ile hem GET hem POST işlemlerinde sahiplik/IDOR kontrolleri uygulanır.
- **Çoklu Klinik, Hizmet & Veteriner Yönetimi:** Klinik çalışma saatleri, hizmet süre/ücret tanımları (`decimal(18,2)`), veteriner-hizmet eşleştirmeleri, haftalık çalışma saatleri (`TimeOnly`) ve pasif veteriner hesap kilitleme.
- **Evcil Hayvan & Aşı Takip Modülü:** Fotoğraf yükleme (2 MB / JPG-PNG-WEBP doğrulamalı), aşı geçmişi ve yaklaşan aşı takvimi.
- **Süre Duyarlı Randevu & Çakışma Motoru:** Klinik mesai saati, veteriner müsaitlik aralığı, hizmet süresi bazlı hekim çakışma kontrolü, aynı evcil hayvan için çift randevu engelleme ve `Pending -> Approved / Rejected / Completed / Cancelled` onay akışı.
- **Admin Paneli & Raporlama:** KPI özet kartları, onay bekleyen randevu kuyruğu ve `GET /api/reports/service-revenue` üzerinden filtrelenebilir hizmet bazlı ciro raporu.
- **Yetkilendirmeli MCP Sunucusu (`/mcp`):** Yapay zekâ asistanlarının `Authorization: Bearer <token>` veya `X-API-Key: <token>` başlığıyla yalnızca ilgili kullanıcının verilerine erişerek sorgulama ve randevu oluşturma yapabilmesi.

## Teknoloji Yığını

- **Backend:** .NET 10 (ASP.NET Core MVC + Web API)
- **Veritabanı & ORM:** PostgreSQL + Entity Framework Core 10 (`Npgsql.EntityFrameworkCore.PostgreSQL`)
- **Kimlik Doğrulama:** ASP.NET Core Identity + Kullanıcı Bazlı MCP API Anahtarı (`AspNetUserTokens`)
- **Arayüz:** Razor Views, Bootstrap 5, jQuery Validation
- **MCP Sunucusu:** `ModelContextProtocol.AspNetCore` (`2.4.0`) — Streamable HTTP (`/mcp`)

## Kurulum ve Çalıştırma

1. **PostgreSQL** servisinin çalıştığından emin olun (`postgresql-x64-18` veya kurulu sürüm).
2. [appsettings.json](appsettings.json) içindeki bağlantı dizesini kendi PostgreSQL bilgilerinize göre doğrulayın:
   ```json
   "ConnectionStrings": {
     "DefaultConnection": "Host=localhost;Port=5432;Database=VetRandevuDb;Username=postgres;Password=admin"
   }
   ```
3. Uygulamayı çalıştırın (ilk açılışta `DbInitializer` otomatik olarak EF Core migration'larını uygular ve örnek verileri oluşturur):
   ```powershell
   dotnet run
   ```
4. Tarayıcıdan erişin:
   - HTTP: `http://localhost:5043`
   - HTTPS: `https://localhost:7191`

## Hazır Test Hesapları

Tüm seed hesaplarının şifresi: **`sau`**

| Rol | E-posta | Varsayılan MCP API Token | Açıklama |
| --- | --- | --- | --- |
| **Admin** | `b241210060@sakarya.edu.tr` | `pativet-admin-mcp-token-2026` | Tam yönetim + Admin Paneli + Ciro Raporu API |
| **Vet** | `vet1@pativet.com` | `/Account/McpAccess` üzerinden üretilir | Vet. Hek. Ayşe Demir (Merkez Kliniği) |
| **Vet** | `vet2@pativet.com` | `/Account/McpAccess` üzerinden üretilir | Vet. Hek. Mehmet Kaya (Merkez Kliniği) |
| **Vet** | `vet3@pativet.com` | `/Account/McpAccess` üzerinden üretilir | Vet. Hek. Zeynep Aydın (Adapazarı Kliniği) |
| **Member** | `uye1@pativet.com` | `pativet-uye1-mcp-token-2026` | Ahmet Yılmaz (`Pamuk`, `Karabaş`) |
| **Member** | `uye2@pativet.com` | `pativet-uye2-mcp-token-2026` | Elif Kaya (`Boncuk`) |

> Oturum açan her kullanıcı üst menüdeki **MCP Anahtarı** (`/Account/McpAccess`) sayfasından kendi anahtarını görüntüleyebilir veya yenileyebilir.

## REST API Uç Noktaları

| Metot | Uç Nokta | Yetki | Açıklama |
| --- | --- | --- | --- |
| `GET` | `/api/clinics` & `/api/clinics/{id}` | Herkese Açık | Aktif klinikleri listeler / detay getirir |
| `GET` | `/api/services?clinicId=` & `/api/services/{id}` | Herkese Açık | Aktif klinik hizmetlerini listeler |
| `GET` | `/api/veterinarians?clinicId=&serviceId=&specialty=` | Herkese Açık | Uzmanlık / hizmet / klinik bazlı aktif hekimleri filtreler |
| `GET` | `/api/appointments/available-vets?serviceId=&date=yyyy-MM-dd&veterinarianId=` | Herkese Açık | Seçilen hizmet ve tarih için uygun hekimleri ve boş saatleri döndürür |
| `GET` | `/api/appointments` & `/api/appointments/{id}` | Giriş Gerekli | Rol kapsamı + IDOR korumalı randevu sorgulama |
| `GET` | `/api/pets/{petId}/vaccinations` & `/upcoming` | Giriş Gerekli | Evcil hayvanın aşı geçmişi ve yaklaşan aşıları (IDOR korumalı) |
| `GET` | `/api/reports/service-revenue?clinicId=&fromDate=&toDate=` | `Admin` | Hizmet türüne göre randevu sayısı, gerçekleşen ve beklenen ciro raporu |

## MCP Sunucusu (`/mcp`) ve MCP Inspector ile Test

Uygulama çalışırken Streamable HTTP MCP uç noktası `http://localhost:5043/mcp` adresinde hizmet verir (`/mcp` yolu MCP Inspector'ın kendi imzalı sertifika hatasına takılmaması için HTTPS yönlendirmesinden muaf tutulmuştur).

### MCP Araçları

| Araç | Yetki | Açıklama |
| --- | --- | --- |
| `klinikleri_listele` | Herkese Açık | Aktif veteriner kliniklerini listeler |
| `hizmetleri_listele` | Herkese Açık | Aktif hizmetleri (`klinikId` opsiyonel) listeler |
| `uygun_saatler` | Herkese Açık | `hizmetId` ve `tarih` (`yyyy-MM-dd`) için uygun hekimleri ve boş saatleri hesaplar |
| `evcil_hayvanlarim` | Bearer / API Key | Yalnızca oturum açmış kullanıcının aktif evcil hayvanlarını listeler |
| `asi_takvimi` | Bearer / API Key | Kullanıcının belirttiği hayvanın (`hayvanAdi`) aşı geçmişi ve sıradaki aşısını getirir |
| `randevu_olustur` | Bearer / API Key | Kullanıcının kendi hayvanı için çakışma kontrollü `Bekliyor` durumunda randevu oluşturur |

### MCP Inspector Bağlantısı

```powershell
npx @modelcontextprotocol/inspector
```

1. **Transport Type:** `Streamable HTTP`
2. **URL:** `http://localhost:5043/mcp`
3. **Custom Headers:** `Authorization: Bearer pativet-uye1-mcp-token-2026`
4. **Connect** -> **Tools** sekmesinden `uygun_saatler`, `asi_takvimi` (`hayvanAdi: "Pamuk"`) ve `randevu_olustur` araçlarını doğrudan test edebilirsiniz.
