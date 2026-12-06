using Microsoft.EntityFrameworkCore;
using VetRandevuSistemi.Data;
using VetRandevuSistemi.Models.DTOs;
using VetRandevuSistemi.Models.Entities;
using VetRandevuSistemi.Services.Interfaces;

namespace VetRandevuSistemi.Services.Implementations;

public class PetService(AppDbContext db) : IPetService
{
    public async Task<IReadOnlyList<PetDto>> GetAllAsync(
        string? ownerUserId = null,
        string? search = null,
        bool onlyActive = true,
        CancellationToken ct = default)
    {
        var query = db.Pets
            .AsNoTracking()
            .Include(p => p.Owner)
            .AsQueryable();

        if (onlyActive)
            query = query.Where(p => p.IsActive);

        if (!string.IsNullOrWhiteSpace(ownerUserId))
            query = query.Where(p => p.OwnerId == ownerUserId);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = $"%{search.Trim()}%";
            query = query.Where(p =>
                EF.Functions.ILike(p.Name, pattern) ||
                EF.Functions.ILike(p.Species, pattern) ||
                EF.Functions.ILike(p.Breed, pattern) ||
                EF.Functions.ILike(p.Owner.FullName, pattern));
        }

        return await query
            .OrderBy(p => p.Name)
            .Select(p => ToDto(p))
            .ToListAsync(ct);
    }

    public async Task<(OperationStatus Status, PetDto? Data)> GetByIdAsync(
        int id,
        string? actingOwnerUserId = null,
        bool onlyActive = false,
        CancellationToken ct = default)
    {
        var pet = await db.Pets
            .AsNoTracking()
            .Include(p => p.Owner)
            .FirstOrDefaultAsync(p => p.Id == id, ct);

        if (pet is null || (onlyActive && !pet.IsActive))
            return (OperationStatus.NotFound, null);

        if (actingOwnerUserId is not null && pet.OwnerId != actingOwnerUserId)
            return (OperationStatus.Forbidden, null);

        return (OperationStatus.Ok, ToDto(pet));
    }

    public async Task<(bool Success, string? Error, PetDto? Data)> CreateAsync(
        string ownerUserId,
        CreatePetDto dto,
        CancellationToken ct = default)
    {
        var validationError = ValidatePetFields(dto.BirthDate, dto.WeightKg);
        if (validationError is not null)
            return (false, validationError, null);

        var owner = await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == ownerUserId, ct);
        if (owner is null)
            return (false, "Hayvan sahibi hesabı bulunamadı.", null);

        var pet = new Pet
        {
            OwnerId = ownerUserId,
            Name = dto.Name.Trim(),
            Species = dto.Species.Trim(),
            Breed = dto.Breed.Trim(),
            BirthDate = dto.BirthDate,
            WeightKg = decimal.Round(dto.WeightKg, 2),
            PhotoPath = string.IsNullOrWhiteSpace(dto.PhotoPath) ? null : dto.PhotoPath.Trim(),
            IsActive = true
        };

        db.Pets.Add(pet);
        await db.SaveChangesAsync(ct);

        pet.Owner = owner;
        return (true, null, ToDto(pet));
    }

    public async Task<(OperationStatus Status, string? Error, PetDto? Data)> UpdateAsync(
        UpdatePetDto dto,
        string? actingOwnerUserId = null,
        bool allowIsActiveChange = false,
        CancellationToken ct = default)
    {
        var pet = await db.Pets
            .Include(p => p.Owner)
            .FirstOrDefaultAsync(p => p.Id == dto.Id, ct);

        if (pet is null)
            return (OperationStatus.NotFound, "Evcil hayvan kaydı bulunamadı.", null);

        if (actingOwnerUserId is not null && pet.OwnerId != actingOwnerUserId)
            return (OperationStatus.Forbidden, "Yalnızca kendi evcil hayvanlarınızı düzenleyebilirsiniz.", null);

        if (actingOwnerUserId is not null && !pet.IsActive)
            return (OperationStatus.NotFound, "Evcil hayvan kaydı bulunamadı.", null);

        var validationError = ValidatePetFields(dto.BirthDate, dto.WeightKg);
        if (validationError is not null)
            return (OperationStatus.BadRequest, validationError, null);

        pet.Name = dto.Name.Trim();
        pet.Species = dto.Species.Trim();
        pet.Breed = dto.Breed.Trim();
        pet.BirthDate = dto.BirthDate;
        pet.WeightKg = decimal.Round(dto.WeightKg, 2);

        if (dto.ReplacePhoto)
            pet.PhotoPath = string.IsNullOrWhiteSpace(dto.PhotoPath) ? null : dto.PhotoPath.Trim();

        if (allowIsActiveChange)
            pet.IsActive = dto.IsActive;

        await db.SaveChangesAsync(ct);
        return (OperationStatus.Ok, null, ToDto(pet));
    }

    public async Task<(OperationStatus Status, string? Error)> DeleteAsync(
        int id,
        string? actingOwnerUserId = null,
        CancellationToken ct = default)
    {
        var pet = await db.Pets.FirstOrDefaultAsync(p => p.Id == id, ct);
        if (pet is null)
            return (OperationStatus.NotFound, "Evcil hayvan kaydı bulunamadı.");

        if (actingOwnerUserId is not null && pet.OwnerId != actingOwnerUserId)
            return (OperationStatus.Forbidden, "Yalnızca kendi evcil hayvanlarınızı silebilirsiniz.");

        pet.IsActive = false;
        await db.SaveChangesAsync(ct);
        return (OperationStatus.Ok, null);
    }

    private static string? ValidatePetFields(DateOnly birthDate, decimal weightKg)
    {
        if (birthDate > DateOnly.FromDateTime(DateTime.Today))
            return "Doğum tarihi bugünden ileri bir tarih olamaz.";

        if (weightKg <= 0 || weightKg > 500)
            return "Kilo 0,01 ile 500 kg arasında olmalıdır.";

        return null;
    }

    private static PetDto ToDto(Pet p) =>
        new(
            p.Id,
            p.Owner.FullName,
            p.Owner.Email ?? string.Empty,
            p.Name,
            p.Species,
            p.Breed,
            p.BirthDate,
            p.WeightKg,
            p.PhotoPath,
            p.IsActive);
}
