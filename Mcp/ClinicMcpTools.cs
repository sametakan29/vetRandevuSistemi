using System.ComponentModel;
using System.Globalization;
using ModelContextProtocol.Server;
using VetRandevuSistemi.Services.Interfaces;

namespace VetRandevuSistemi.Mcp;

/// <summary>
/// Genel klinik, hizmet ve müsait randevu saati sorgulama MCP araçları.
/// İş kuralları MVC ve REST API ile aynı servis katmanından gelir.
/// </summary>
[McpServerToolType]
public class ClinicMcpTools(
    IClinicService clinicService,
    IServiceCatalogService serviceCatalogService,
    IAppointmentService appointmentService)
{
    [McpServerTool(Name = "klinikleri_listele")]
    [Description("Sistemde tanımlı aktif veteriner kliniklerini, adres, telefon ve çalışma saatleri ile birlikte listeler.")]
    public async Task<object> ListClinicsAsync(CancellationToken ct = default)
    {
        var clinics = await clinicService.GetAllAsync(onlyActive: true, ct);
        return clinics;
    }

    [McpServerTool(Name = "hizmetleri_listele")]
    [Description("Aktif klinik hizmetlerini (ID, ad, süre ve ücret bilgileriyle) listeler. İsteğe bağlı olarak klinikId ile filtrelenebilir.")]
    public async Task<object> ListServicesAsync(
        [Description("Opsiyonel klinik kimliği (ID). Boş bırakılırsa tüm aktif kliniklerin hizmetleri listelenir.")]
        int? klinikId = null,
        CancellationToken ct = default)
    {
        if (klinikId is <= 0)
            return new { success = false, message = "Geçersiz klinik kimliği." };

        var services = await serviceCatalogService.GetAllAsync(klinikId, onlyActive: true, ct);
        return new { success = true, data = services };
    }

    [McpServerTool(Name = "uygun_saatler")]
    [Description("Belirli bir hizmet ve tarih için uygun veteriner hekimleri ve boş randevu saat aralıklarını hesaplar.")]
    public async Task<object> GetAvailableSlotsAsync(
        [Description("Hizmet kimliği (ID). hizmetleri_listele aracı ile öğrenilebilir.")]
        int hizmetId,
        [Description("Sorgulanacak randevu tarihi (yyyy-MM-dd formatında, örn. 2026-12-20).")]
        string tarih,
        [Description("Opsiyonel veteriner hekim kimliği (ID).")]
        int? veterinerId = null,
        CancellationToken ct = default)
    {
        if (!DateOnly.TryParseExact(
                tarih?.Trim(),
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var parsedDate))
        {
            return new { success = false, message = "Geçersiz tarih formatı. Tarih 'yyyy-MM-dd' formatında olmalıdır (örn. 2026-12-20)." };
        }

        var (status, error, data) = await appointmentService.GetAvailableSlotsAsync(
            hizmetId,
            parsedDate,
            veterinerId,
            ct);

        if (status != OperationStatus.Ok || data is null)
            return new { success = false, message = error ?? "Uygun saatler sorgulanamadı." };

        var message = data.Veterinarians.Count == 0
            ? "Seçilen tarih ve hizmet için boş randevu saati bulunmamaktadır."
            : $"{data.Veterinarians.Count} veteriner hekim için uygun saatler listelendi.";

        return new { success = true, message, data };
    }
}
