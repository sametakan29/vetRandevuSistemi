using VetRandevuSistemi.Models.Entities;

namespace VetRandevuSistemi.Models.DTOs;

public record AppointmentDto(
    int Id,
    int ClinicId,
    string ClinicName,
    int PetId,
    string PetName,
    string PetSpecies,
    string OwnerFullName,
    string OwnerEmail,
    int VeterinarianId,
    string VeterinarianName,
    int ServiceId,
    string ServiceName,
    DateOnly AppointmentDate,
    string StartTime,
    string EndTime,
    int DurationMinutes,
    decimal Price,
    AppointmentStatus Status,
    string StatusText,
    string? OwnerNotes,
    string? ExaminationNotes,
    string? DecisionReason,
    DateTime CreatedAtUtc);

public record CreateAppointmentDto(
    int PetId,
    int ServiceId,
    int VeterinarianId,
    DateOnly AppointmentDate,
    TimeOnly StartTime,
    string? OwnerNotes);

public record AvailableSlotDto(
    string StartTime,
    string EndTime);

public record VetAvailableSlotsDto(
    int VeterinarianId,
    string VeterinarianName,
    string Specialties,
    int ClinicId,
    string ClinicName,
    IReadOnlyList<AvailableSlotDto> AvailableSlots);

public record ServiceAvailabilityResultDto(
    int ServiceId,
    string ServiceName,
    int DurationMinutes,
    decimal Price,
    int ClinicId,
    string ClinicName,
    DateOnly Date,
    IReadOnlyList<VetAvailableSlotsDto> Veterinarians);

public record ServiceRevenueReportItemDto(
    int ServiceId,
    string ServiceName,
    string ClinicName,
    int TotalAppointments,
    int PendingAppointments,
    int ApprovedAppointments,
    int CompletedAppointments,
    decimal RealizedRevenue,
    decimal ExpectedRevenue);

public record ServiceRevenueReportDto(
    int? ClinicId,
    DateOnly? FromDate,
    DateOnly? ToDate,
    int TotalAppointments,
    int PendingAppointments,
    int ApprovedAppointments,
    int CompletedAppointments,
    decimal TotalRealizedRevenue,
    decimal TotalExpectedRevenue,
    IReadOnlyList<ServiceRevenueReportItemDto> Items);
