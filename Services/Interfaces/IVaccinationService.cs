using VetRandevuSistemi.Models.DTOs;

namespace VetRandevuSistemi.Services.Interfaces;

/// <summary>
/// Aşı kayıtları ve takibi için ortak iş mantığı servisi (HttpContext/MVC bağımlılığı içermez).
/// </summary>
public interface IVaccinationService
{
    Task<IReadOnlyList<VaccinationRecordDto>> GetAllAsync(
        int? petId = null,
        string? ownerUserId = null,
        bool onlyUpcoming = false,
        bool onlyActive = true,
        CancellationToken ct = default);

    Task<(OperationStatus Status, VaccinationRecordDto? Data)> GetByIdAsync(
        int id,
        string? actingOwnerUserId = null,
        bool onlyActive = false,
        CancellationToken ct = default);

    Task<(OperationStatus Status, PetVaccinationScheduleDto? Data)> GetScheduleForPetAsync(
        int petId,
        string? actingOwnerUserId = null,
        bool onlyActive = true,
        CancellationToken ct = default);

    Task<PetVaccinationScheduleDto?> GetScheduleByPetNameAsync(
        string ownerUserId,
        string petName,
        CancellationToken ct = default);

    Task<(bool Success, string? Error, VaccinationRecordDto? Data)> CreateAsync(
        CreateVaccinationRecordDto dto,
        CancellationToken ct = default);

    Task<(OperationStatus Status, string? Error, VaccinationRecordDto? Data)> UpdateAsync(
        UpdateVaccinationRecordDto dto,
        bool allowIsActiveChange = false,
        CancellationToken ct = default);

    Task<(OperationStatus Status, string? Error)> DeleteAsync(
        int id,
        CancellationToken ct = default);
}
