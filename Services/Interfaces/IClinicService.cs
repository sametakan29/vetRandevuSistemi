using VetRandevuSistemi.Models.DTOs;

namespace VetRandevuSistemi.Services.Interfaces;

/// <summary>
/// Klinik yönetimi için ortak iş mantığı servisi (MVC, REST API ve MCP tarafından paylaşılır).
/// </summary>
public interface IClinicService
{
    Task<IReadOnlyList<ClinicDto>> GetAllAsync(bool onlyActive = false, CancellationToken ct = default);
    Task<ClinicDto?> GetByIdAsync(int id, bool onlyActive = false, CancellationToken ct = default);
    Task<(bool Success, string? Error, ClinicDto? Data)> CreateAsync(CreateClinicDto dto, CancellationToken ct = default);
    Task<(bool Success, string? Error, ClinicDto? Data)> UpdateAsync(UpdateClinicDto dto, CancellationToken ct = default);
    Task<(bool Success, string? Error)> DeleteAsync(int id, CancellationToken ct = default);
}
