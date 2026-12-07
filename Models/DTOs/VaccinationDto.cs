namespace VetRandevuSistemi.Models.DTOs;

public record VaccinationRecordDto(
    int Id,
    int PetId,
    string PetName,
    string PetSpecies,
    string OwnerFullName,
    string VaccineName,
    DateOnly AdministeredDate,
    DateOnly? NextDueDate,
    bool IsUpcoming,
    string? Notes,
    bool IsActive);

public record CreateVaccinationRecordDto(
    int PetId,
    string VaccineName,
    DateOnly AdministeredDate,
    DateOnly? NextDueDate,
    string? Notes);

public record UpdateVaccinationRecordDto(
    int Id,
    int PetId,
    string VaccineName,
    DateOnly AdministeredDate,
    DateOnly? NextDueDate,
    string? Notes,
    bool IsActive);
