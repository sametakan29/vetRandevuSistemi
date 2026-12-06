namespace VetRandevuSistemi.Models.DTOs;

public record PetDto(
    int Id,
    string OwnerFullName,
    string OwnerEmail,
    string Name,
    string Species,
    string Breed,
    DateOnly BirthDate,
    decimal WeightKg,
    string? PhotoPath,
    bool IsActive);

public record CreatePetDto(
    string Name,
    string Species,
    string Breed,
    DateOnly BirthDate,
    decimal WeightKg,
    string? PhotoPath);

public record UpdatePetDto(
    int Id,
    string Name,
    string Species,
    string Breed,
    DateOnly BirthDate,
    decimal WeightKg,
    string? PhotoPath,
    bool ReplacePhoto,
    bool IsActive);
