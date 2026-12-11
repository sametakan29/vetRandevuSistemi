using VetRandevuSistemi.Models.DTOs;
using VetRandevuSistemi.Models.Entities;

namespace VetRandevuSistemi.Services.Interfaces;

/// <summary>
/// Randevu oluşturma, çakışma kontrolü, müsait saat hesaplama ve onay akışı için ortak iş mantığı servisi.
/// HttpContext/MVC bağımlılığı içermez (MVC, REST API ve MCP aynı servisi paylaşır).
/// </summary>
public interface IAppointmentService
{
    Task<IReadOnlyList<AppointmentDto>> GetAllAsync(
        string? ownerUserId = null,
        int? veterinarianId = null,
        int? clinicId = null,
        AppointmentStatus? status = null,
        DateOnly? fromDate = null,
        DateOnly? toDate = null,
        CancellationToken ct = default);

    Task<(OperationStatus Status, AppointmentDto? Data)> GetByIdAsync(
        int id,
        string? actingOwnerUserId = null,
        int? actingVeterinarianId = null,
        CancellationToken ct = default);

    Task<(OperationStatus Status, string? Error, ServiceAvailabilityResultDto? Data)> GetAvailableSlotsAsync(
        int serviceId,
        DateOnly date,
        int? veterinarianId = null,
        CancellationToken ct = default);

    Task<(OperationStatus Status, string? Error, AppointmentDto? Data)> CreateAsync(
        CreateAppointmentDto dto,
        string? actingOwnerUserId = null,
        CancellationToken ct = default);

    Task<(OperationStatus Status, string? Error, AppointmentDto? Data)> ApproveAsync(
        int id,
        int? actingVeterinarianId = null,
        CancellationToken ct = default);

    Task<(OperationStatus Status, string? Error, AppointmentDto? Data)> RejectAsync(
        int id,
        string? reason,
        int? actingVeterinarianId = null,
        CancellationToken ct = default);

    Task<(OperationStatus Status, string? Error, AppointmentDto? Data)> CompleteAsync(
        int id,
        string examinationNotes,
        int? actingVeterinarianId = null,
        CancellationToken ct = default);

    Task<(OperationStatus Status, string? Error, AppointmentDto? Data)> CancelAsync(
        int id,
        string? reason,
        string? actingOwnerUserId = null,
        CancellationToken ct = default);

    Task<IReadOnlyList<ServiceRevenueReportItemDto>> GetServiceRevenueReportAsync(
        int? clinicId = null,
        DateOnly? fromDate = null,
        DateOnly? toDate = null,
        CancellationToken ct = default);
}
