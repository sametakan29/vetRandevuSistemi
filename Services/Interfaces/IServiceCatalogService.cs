using VetRandevuSistemi.Models.DTOs;

namespace VetRandevuSistemi.Services.Interfaces;

/// <summary>
/// Klinik hizmet kataloğu için ortak iş mantığı servisi (HttpContext/MVC bağımlılığı içermez).
/// </summary>
public interface IServiceCatalogService
{
    Task<IReadOnlyList<ServiceItemDto>> GetAllAsync(int? clinicId = null, bool onlyActive = true, CancellationToken ct = default);
    Task<ServiceItemDto?> GetByIdAsync(int id, bool onlyActive = false, CancellationToken ct = default);
    Task<(bool Success, string? Error, ServiceItemDto? Data)> CreateAsync(CreateServiceItemDto dto, CancellationToken ct = default);
    Task<(bool Success, string? Error, ServiceItemDto? Data)> UpdateAsync(UpdateServiceItemDto dto, CancellationToken ct = default);
    Task<(bool Success, string? Error)> DeleteAsync(int id, CancellationToken ct = default);
}
