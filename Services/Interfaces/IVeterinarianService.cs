using VetRandevuSistemi.Models.DTOs;

namespace VetRandevuSistemi.Services.Interfaces;

public enum OperationStatus
{
    Ok,
    BadRequest,
    NotFound,
    Forbidden
}

/// <summary>
/// Veteriner hekim ve müsaitlik yönetimi için ortak iş mantığı servisi (HttpContext/MVC bağımlılığı içermez).
/// </summary>
public interface IVeterinarianService
{
    Task<IReadOnlyList<VeterinarianDto>> GetAllAsync(
        int? clinicId = null,
        int? serviceId = null,
        string? specialty = null,
        bool onlyActive = true,
        CancellationToken ct = default);

    Task<VeterinarianDto?> GetByIdAsync(int id, bool onlyActive = false, CancellationToken ct = default);
    Task<int?> GetIdByUserIdAsync(string userId, CancellationToken ct = default);
    Task<bool> IsOwnedByUserAsync(int veterinarianId, string userId, CancellationToken ct = default);

    Task<(bool Success, string? Error, VeterinarianDto? Data)> CreateAsync(CreateVeterinarianDto dto, CancellationToken ct = default);
    Task<(bool Success, string? Error, VeterinarianDto? Data)> UpdateAsync(UpdateVeterinarianDto dto, CancellationToken ct = default);
    Task<(bool Success, string? Error)> DeleteAsync(int id, CancellationToken ct = default);

    Task<(OperationStatus Status, string? Error, VetAvailabilityDto? Data)> AddAvailabilityAsync(
        CreateVetAvailabilityDto dto,
        string? actingVetUserId = null,
        CancellationToken ct = default);

    Task<(OperationStatus Status, string? Error, int? VeterinarianId)> DeleteAvailabilityAsync(
        int availabilityId,
        string? actingVetUserId = null,
        CancellationToken ct = default);
}
