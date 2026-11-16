using System.ComponentModel;
using ModelContextProtocol.Server;
using VetRandevuSistemi.Services.Interfaces;

namespace VetRandevuSistemi.Mcp;

/// <summary>
/// İlk ince dikey katman doğrulaması için klinik sorgulama MCP aracı.
/// İş kuralları MVC ve REST API ile aynı servis katmanından (IClinicService) gelir.
/// </summary>
[McpServerToolType]
public class ClinicMcpTools(IClinicService clinicService)
{
    [McpServerTool(Name = "klinikleri_listele")]
    [Description("Sistemde tanımlı aktif veteriner kliniklerini, adres, telefon ve çalışma saatleri ile birlikte listeler.")]
    public async Task<object> ListClinicsAsync(CancellationToken ct = default)
    {
        var clinics = await clinicService.GetAllAsync(onlyActive: true, ct);
        return clinics;
    }
}
