using Microsoft.EntityFrameworkCore;
using VetRandevuSistemi.Data;
using VetRandevuSistemi.Models.DTOs;
using VetRandevuSistemi.Models.Entities;
using VetRandevuSistemi.Services.Interfaces;

namespace VetRandevuSistemi.Services.Implementations;

public class VaccinationService(AppDbContext db) : IVaccinationService
{
    public async Task<IReadOnlyList<VaccinationRecordDto>> GetAllAsync(
        int? petId = null,
        string? ownerUserId = null,
        bool onlyUpcoming = false,
        bool onlyActive = true,
        CancellationToken ct = default)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);

        var query = db.VaccinationRecords
            .AsNoTracking()
            .Include(v => v.Pet)
                .ThenInclude(p => p.Owner)
            .AsQueryable();

        if (onlyActive)
            query = query.Where(v => v.IsActive && v.Pet.IsActive);

        if (petId.HasValue)
            query = query.Where(v => v.PetId == petId.Value);

        if (!string.IsNullOrWhiteSpace(ownerUserId))
            query = query.Where(v => v.Pet.OwnerId == ownerUserId);

        if (onlyUpcoming)
            query = query.Where(v => v.NextDueDate != null && v.NextDueDate >= today);

        var records = await query
            .OrderByDescending(v => v.AdministeredDate)
            .ThenBy(v => v.VaccineName)
            .ToListAsync(ct);

        return records.Select(v => ToDto(v, today)).ToList();
    }

    public async Task<(OperationStatus Status, VaccinationRecordDto? Data)> GetByIdAsync(
        int id,
        string? actingOwnerUserId = null,
        bool onlyActive = false,
        CancellationToken ct = default)
    {
        var record = await db.VaccinationRecords
            .AsNoTracking()
            .Include(v => v.Pet)
                .ThenInclude(p => p.Owner)
            .FirstOrDefaultAsync(v => v.Id == id, ct);

        if (record is null || (onlyActive && (!record.IsActive || !record.Pet.IsActive)))
            return (OperationStatus.NotFound, null);

        if (actingOwnerUserId is not null && record.Pet.OwnerId != actingOwnerUserId)
            return (OperationStatus.Forbidden, null);

        var today = DateOnly.FromDateTime(DateTime.Today);
        return (OperationStatus.Ok, ToDto(record, today));
    }

    public async Task<(OperationStatus Status, PetVaccinationScheduleDto? Data)> GetScheduleForPetAsync(
        int petId,
        string? actingOwnerUserId = null,
        bool onlyActive = true,
        CancellationToken ct = default)
    {
        var pet = await db.Pets
            .AsNoTracking()
            .Include(p => p.Owner)
            .FirstOrDefaultAsync(p => p.Id == petId, ct);

        if (pet is null || (onlyActive && !pet.IsActive))
            return (OperationStatus.NotFound, null);

        if (actingOwnerUserId is not null && pet.OwnerId != actingOwnerUserId)
            return (OperationStatus.Forbidden, null);

        var schedule = await BuildScheduleDtoAsync(pet, onlyActive, ct);
        return (OperationStatus.Ok, schedule);
    }

    public async Task<PetVaccinationScheduleDto?> GetScheduleByPetNameAsync(
        string ownerUserId,
        string petName,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(petName))
            return null;

        var trimmed = petName.Trim();
        var pet = await db.Pets
            .AsNoTracking()
            .Include(p => p.Owner)
            .FirstOrDefaultAsync(
                p => p.OwnerId == ownerUserId && p.IsActive && EF.Functions.ILike(p.Name, trimmed),
                ct);

        if (pet is null)
            return null;

        return await BuildScheduleDtoAsync(pet, onlyActive: true, ct);
    }

    private async Task<PetVaccinationScheduleDto> BuildScheduleDtoAsync(
        Pet pet,
        bool onlyActive,
        CancellationToken ct)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);

        var query = db.VaccinationRecords
            .AsNoTracking()
            .Where(v => v.PetId == pet.Id);

        if (onlyActive)
            query = query.Where(v => v.IsActive);

        var records = await query
            .OrderByDescending(v => v.AdministeredDate)
            .ThenBy(v => v.VaccineName)
            .ToListAsync(ct);

        foreach (var r in records)
            r.Pet = pet;

        var history = records.Select(v => ToDto(v, today)).ToList();
        var upcoming = history
            .Where(v => v.IsUpcoming && v.NextDueDate.HasValue)
            .OrderBy(v => v.NextDueDate)
            .ThenBy(v => v.VaccineName)
            .ToList();

        return new PetVaccinationScheduleDto(
            pet.Id,
            pet.Name,
            pet.Species,
            pet.Breed,
            upcoming.FirstOrDefault(),
            upcoming,
            history);
    }

    public async Task<(bool Success, string? Error, VaccinationRecordDto? Data)> CreateAsync(
        CreateVaccinationRecordDto dto,
        CancellationToken ct = default)
    {
        var validationError = ValidateDates(dto.AdministeredDate, dto.NextDueDate);
        if (validationError is not null)
            return (false, validationError, null);

        var pet = await db.Pets
            .AsNoTracking()
            .Include(p => p.Owner)
            .FirstOrDefaultAsync(p => p.Id == dto.PetId, ct);

        if (pet is null || !pet.IsActive)
            return (false, "Geçerli ve aktif bir evcil hayvan seçilmelidir.", null);

        if (dto.AdministeredDate < pet.BirthDate)
            return (false, "Aşı uygulama tarihi evcil hayvanın doğum tarihinden önce olamaz.", null);

        var record = new VaccinationRecord
        {
            PetId = dto.PetId,
            VaccineName = dto.VaccineName.Trim(),
            AdministeredDate = dto.AdministeredDate,
            NextDueDate = dto.NextDueDate,
            Notes = string.IsNullOrWhiteSpace(dto.Notes) ? null : dto.Notes.Trim(),
            IsActive = true
        };

        db.VaccinationRecords.Add(record);
        await db.SaveChangesAsync(ct);

        record.Pet = pet;
        return (true, null, ToDto(record, DateOnly.FromDateTime(DateTime.Today)));
    }

    public async Task<(OperationStatus Status, string? Error, VaccinationRecordDto? Data)> UpdateAsync(
        UpdateVaccinationRecordDto dto,
        bool allowIsActiveChange = false,
        CancellationToken ct = default)
    {
        var record = await db.VaccinationRecords
            .Include(v => v.Pet)
                .ThenInclude(p => p.Owner)
            .FirstOrDefaultAsync(v => v.Id == dto.Id, ct);

        if (record is null)
            return (OperationStatus.NotFound, "Aşı kaydı bulunamadı.", null);

        var validationError = ValidateDates(dto.AdministeredDate, dto.NextDueDate);
        if (validationError is not null)
            return (OperationStatus.BadRequest, validationError, null);

        var pet = record.PetId == dto.PetId
            ? record.Pet
            : await db.Pets.AsNoTracking().Include(p => p.Owner).FirstOrDefaultAsync(p => p.Id == dto.PetId, ct);

        if (pet is null || (record.PetId != dto.PetId && !pet.IsActive))
            return (OperationStatus.BadRequest, "Geçerli ve aktif bir evcil hayvan seçilmelidir.", null);

        if (dto.AdministeredDate < pet.BirthDate)
            return (OperationStatus.BadRequest, "Aşı uygulama tarihi evcil hayvanın doğum tarihinden önce olamaz.", null);

        record.PetId = dto.PetId;
        record.VaccineName = dto.VaccineName.Trim();
        record.AdministeredDate = dto.AdministeredDate;
        record.NextDueDate = dto.NextDueDate;
        record.Notes = string.IsNullOrWhiteSpace(dto.Notes) ? null : dto.Notes.Trim();

        if (allowIsActiveChange)
            record.IsActive = dto.IsActive;

        await db.SaveChangesAsync(ct);

        record.Pet = pet;
        return (OperationStatus.Ok, null, ToDto(record, DateOnly.FromDateTime(DateTime.Today)));
    }

    public async Task<(OperationStatus Status, string? Error)> DeleteAsync(int id, CancellationToken ct = default)
    {
        var record = await db.VaccinationRecords.FirstOrDefaultAsync(v => v.Id == id, ct);
        if (record is null)
            return (OperationStatus.NotFound, "Aşı kaydı bulunamadı.");

        record.IsActive = false;
        await db.SaveChangesAsync(ct);
        return (OperationStatus.Ok, null);
    }

    private static string? ValidateDates(DateOnly administeredDate, DateOnly? nextDueDate)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        if (administeredDate > today)
            return "Aşı uygulama tarihi bugünden ileri bir tarih olamaz.";

        if (nextDueDate.HasValue && nextDueDate.Value <= administeredDate)
            return "Bir sonraki doz tarihi, uygulama tarihinden sonra olmalıdır.";

        return null;
    }

    private static VaccinationRecordDto ToDto(VaccinationRecord v, DateOnly today) =>
        new(
            v.Id,
            v.PetId,
            v.Pet.Name,
            v.Pet.Species,
            v.Pet.Owner.FullName,
            v.VaccineName,
            v.AdministeredDate,
            v.NextDueDate,
            v.NextDueDate.HasValue && v.NextDueDate.Value >= today,
            v.Notes,
            v.IsActive);
}
