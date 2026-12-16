using System.ComponentModel;
using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using ModelContextProtocol.Server;
using VetRandevuSistemi.Models.DTOs;
using VetRandevuSistemi.Services.Interfaces;

namespace VetRandevuSistemi.Mcp;

/// <summary>
/// Oturum açmış (kimliği doğrulanmış) kullanıcının yalnızca kendi evcil hayvanları için
/// aşı takvimi sorgulama ve randevu oluşturma MCP araçları.
/// </summary>
[McpServerToolType]
[Authorize]
public class PetAppointmentMcpTools(
    IHttpContextAccessor httpContextAccessor,
    IPetService petService,
    IVaccinationService vaccinationService,
    IAppointmentService appointmentService)
{
    private static readonly CultureInfo TurkishCulture = CultureInfo.GetCultureInfo("tr-TR");

    [McpServerTool(Name = "evcil_hayvanlarim")]
    [Description("Oturum açmış kullanıcıya ait aktif evcil hayvanları listeler.")]
    public async Task<object> ListMyPetsAsync(CancellationToken ct = default)
    {
        var userId = GetCurrentUserId();
        if (string.IsNullOrEmpty(userId))
            return new { success = false, message = "Bu işlem için kimlik doğrulaması gereklidir." };

        var pets = await petService.GetAllAsync(ownerUserId: userId, onlyActive: true, ct: ct);
        return new { success = true, data = pets };
    }

    [McpServerTool(Name = "asi_takvimi")]
    [Description("Oturum açmış kullanıcının belirttiği evcil hayvanına ait aşı geçmişini ve bir sonraki yaklaşan aşı tarihini getirir.")]
    public async Task<object> GetVaccinationScheduleAsync(
        [Description("Kullanıcıya ait evcil hayvanın adı (örn. Pamuk, Karabaş).")]
        string hayvanAdi,
        CancellationToken ct = default)
    {
        var userId = GetCurrentUserId();
        if (string.IsNullOrEmpty(userId))
            return new { success = false, message = "Bu işlem için kimlik doğrulaması gereklidir." };

        if (string.IsNullOrWhiteSpace(hayvanAdi))
            return new { success = false, message = "Evcil hayvan adı boş olamaz." };

        var schedule = await vaccinationService.GetScheduleByPetNameAsync(userId, hayvanAdi.Trim(), ct);
        if (schedule is null)
        {
            return new
            {
                success = false,
                message = $"'{hayvanAdi.Trim()}' adında size ait aktif bir evcil hayvan bulunamadı."
            };
        }

        return new { success = true, data = schedule };
    }

    [McpServerTool(Name = "randevu_olustur")]
    [Description("Oturum açmış kullanıcının kendi evcil hayvanı için seçilen hizmet, veteriner hekim, tarih ve saatte 'Bekliyor' durumunda yeni randevu oluşturur. Çakışma ve çalışma saatleri otomatik kontrol edilir.")]
    public async Task<object> CreateAppointmentAsync(
        [Description("Kullanıcıya ait evcil hayvanın adı (örn. Pamuk).")]
        string hayvanAdi,
        [Description("Alınacak hizmetin kimliği (ID). hizmetleri_listele aracı ile öğrenilebilir.")]
        int hizmetId,
        [Description("Randevu alınacak veteriner hekimin kimliği (ID). uygun_saatler aracı ile öğrenilebilir.")]
        int veterinerId,
        [Description("Randevu tarihi (yyyy-MM-dd formatında, örn. 2026-12-20).")]
        string tarih,
        [Description("Randevu başlangıç saati (HH:mm formatında, örn. 10:00).")]
        string saat,
        [Description("Opsiyonel şikayet veya not.")]
        string? not = null,
        CancellationToken ct = default)
    {
        var userId = GetCurrentUserId();
        if (string.IsNullOrEmpty(userId))
            return new { success = false, message = "Bu işlem için kimlik doğrulaması gereklidir." };

        if (string.IsNullOrWhiteSpace(hayvanAdi))
            return new { success = false, message = "Evcil hayvan adı zorunludur." };

        if (!DateOnly.TryParseExact(
                tarih?.Trim(),
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var parsedDate))
        {
            return new { success = false, message = "Geçersiz tarih formatı. Tarih 'yyyy-MM-dd' formatında olmalıdır (örn. 2026-12-20)." };
        }

        if (!TimeOnly.TryParseExact(
                saat?.Trim(),
                "HH:mm",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var parsedTime))
        {
            return new { success = false, message = "Geçersiz saat formatı. Saat 'HH:mm' formatında olmalıdır (örn. 10:30)." };
        }

        var myPets = await petService.GetAllAsync(ownerUserId: userId, onlyActive: true, ct: ct);
        var targetName = hayvanAdi.Trim();
        var pet = myPets.FirstOrDefault(p =>
            string.Equals(p.Name, targetName, StringComparison.OrdinalIgnoreCase) ||
            TurkishCulture.CompareInfo.Compare(p.Name, targetName, CompareOptions.IgnoreCase) == 0);

        if (pet is null)
        {
            return new
            {
                success = false,
                message = $"'{targetName}' adında size ait aktif bir evcil hayvan bulunamadı."
            };
        }

        var dto = new CreateAppointmentDto(
            pet.Id,
            hizmetId,
            veterinerId,
            parsedDate,
            parsedTime,
            not);

        var (status, error, created) = await appointmentService.CreateAsync(
            dto,
            actingOwnerUserId: userId,
            ct: ct);

        if (status != OperationStatus.Ok || created is null)
            return new { success = false, message = error ?? "Randevu oluşturulamadı." };

        return new
        {
            success = true,
            message = $"{created.PetName} için {created.AppointmentDate:dd.MM.yyyy} {created.StartTime}-{created.EndTime} saatlerinde ({created.VeterinarianName} / {created.ServiceName}) 'Bekliyor' durumunda randevu oluşturuldu.",
            data = created
        };
    }

    private string? GetCurrentUserId() =>
        httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);
}
