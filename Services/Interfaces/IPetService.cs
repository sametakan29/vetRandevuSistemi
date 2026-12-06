using VetRandevuSistemi.Models.DTOs;

namespace VetRandevuSistemi.Services.Interfaces;

/// <summary>
/// Evcil hayvan yönetimi için ortak iş mantığı servisi (HttpContext/MVC bağımlılığı içermez).
/// </summary>
public interface IPetService
{
    Task<IReadOnlyList<PetDto>> GetAllAsync(
        string? ownerUserId = null,
        string? search = null,
        bool onlyActive = true,
        CancellationToken ct = default);

    Task<(OperationStatus Status, PetDto? Data)> GetByIdAsync(
        int id,
        string? actingOwnerUserId = null,
        bool onlyActive = false,
        CancellationToken ct = default);

    Task<(bool Success, string? Error, PetDto? Data)> CreateAsync(
        string ownerUserId,
        CreatePetDto dto,
        CancellationToken ct = default);

    Task<(OperationStatus Status, string? Error, PetDto? Data)> UpdateAsync(
        UpdatePetDto dto,
        string? actingOwnerUserId = null,
        bool allowIsActiveChange = false,
        CancellationToken ct = default);

    Task<(OperationStatus Status, string? Error)> DeleteAsync(
        int id,
        string? actingOwnerUserId = null,
        CancellationToken ct = default);
}
