namespace VetRandevuSistemi.Models.DTOs;

public record VetServiceSummaryDto(
    int Id,
    string Name,
    int DurationMinutes,
    decimal Price);

public record VetAvailabilityDto(
    int Id,
    int VeterinarianId,
    DayOfWeek DayOfWeek,
    string DayName,
    string StartTime,
    string EndTime);

public record VeterinarianDto(
    int Id,
    int ClinicId,
    string ClinicName,
    string ClinicOpeningTime,
    string ClinicClosingTime,
    string Email,
    string FullName,
    string Specialties,
    string? Bio,
    bool IsActive,
    IReadOnlyList<VetServiceSummaryDto> Services,
    IReadOnlyList<VetAvailabilityDto> Availabilities);

public record CreateVeterinarianDto(
    int ClinicId,
    string FullName,
    string Email,
    string Password,
    string Specialties,
    string? Bio,
    IReadOnlyList<int> ServiceIds);

public record UpdateVeterinarianDto(
    int Id,
    int ClinicId,
    string FullName,
    string Specialties,
    string? Bio,
    bool IsActive,
    IReadOnlyList<int> ServiceIds);

public record CreateVetAvailabilityDto(
    int VeterinarianId,
    DayOfWeek DayOfWeek,
    TimeOnly StartTime,
    TimeOnly EndTime);
