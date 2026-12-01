using Microsoft.EntityFrameworkCore;
using VetRandevuSistemi.Data;
using VetRandevuSistemi.Models.DTOs;
using VetRandevuSistemi.Models.Entities;
using VetRandevuSistemi.Services.Interfaces;

namespace VetRandevuSistemi.Services.Implementations;

public class ClinicService(AppDbContext db) : IClinicService
{
    public async Task<IReadOnlyList<ClinicDto>> GetAllAsync(bool onlyActive = false, CancellationToken ct = default)
    {
        var query = db.Clinics.AsNoTracking();
        if (onlyActive)
            query = query.Where(c => c.IsActive);

        return await query
            .OrderBy(c => c.Name)
            .Select(c => ToDto(c))
            .ToListAsync(ct);
    }

    public async Task<ClinicDto?> GetByIdAsync(int id, bool onlyActive = false, CancellationToken ct = default)
    {
        var query = db.Clinics.AsNoTracking();
        if (onlyActive)
            query = query.Where(c => c.IsActive);

        var clinic = await query.FirstOrDefaultAsync(c => c.Id == id, ct);
        return clinic is null ? null : ToDto(clinic);
    }

    public async Task<(bool Success, string? Error, ClinicDto? Data)> CreateAsync(CreateClinicDto dto, CancellationToken ct = default)
    {
        if (dto.ClosingTime <= dto.OpeningTime)
            return (false, "Kapanış saati açılış saatinden sonra olmalıdır.", null);

        var clinic = new Clinic
        {
            Name = dto.Name.Trim(),
            Address = dto.Address.Trim(),
            Phone = dto.Phone.Trim(),
            OpeningTime = dto.OpeningTime,
            ClosingTime = dto.ClosingTime,
            IsActive = true
        };

        db.Clinics.Add(clinic);
        await db.SaveChangesAsync(ct);

        return (true, null, ToDto(clinic));
    }

    public async Task<(bool Success, string? Error, ClinicDto? Data)> UpdateAsync(UpdateClinicDto dto, CancellationToken ct = default)
    {
        if (dto.ClosingTime <= dto.OpeningTime)
            return (false, "Kapanış saati açılış saatinden sonra olmalıdır.", null);

        var clinic = await db.Clinics.FirstOrDefaultAsync(c => c.Id == dto.Id, ct);
        if (clinic is null)
            return (false, "Klinik bulunamadı.", null);

        clinic.Name = dto.Name.Trim();
        clinic.Address = dto.Address.Trim();
        clinic.Phone = dto.Phone.Trim();
        clinic.OpeningTime = dto.OpeningTime;
        clinic.ClosingTime = dto.ClosingTime;
        clinic.IsActive = dto.IsActive;

        await db.SaveChangesAsync(ct);
        return (true, null, ToDto(clinic));
    }

    public async Task<(bool Success, string? Error)> DeleteAsync(int id, CancellationToken ct = default)
    {
        var clinic = await db.Clinics.FirstOrDefaultAsync(c => c.Id == id, ct);
        if (clinic is null)
            return (false, "Klinik bulunamadı.");

        clinic.IsActive = false;
        await db.SaveChangesAsync(ct);
        return (true, null);
    }

    private static ClinicDto ToDto(Clinic c) =>
        new(c.Id, c.Name, c.Address, c.Phone, c.OpeningTime.ToString("HH:mm"), c.ClosingTime.ToString("HH:mm"), c.IsActive);
}
