namespace VetRandevuSistemi.Models.DTOs;

public record ServiceItemDto(
    int Id,
    int ClinicId,
    string ClinicName,
    string Name,
    string? Description,
    int DurationMinutes,
    decimal Price,
    bool IsActive);

public record CreateServiceItemDto(
    int ClinicId,
    string Name,
    string? Description,
    int DurationMinutes,
    decimal Price);

public record UpdateServiceItemDto(
    int Id,
    int ClinicId,
    string Name,
    string? Description,
    int DurationMinutes,
    decimal Price,
    bool IsActive);
