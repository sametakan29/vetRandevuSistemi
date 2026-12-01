using Microsoft.EntityFrameworkCore;
using VetRandevuSistemi.Data;
using VetRandevuSistemi.Models.DTOs;
using VetRandevuSistemi.Models.Entities;
using VetRandevuSistemi.Services.Interfaces;

namespace VetRandevuSistemi.Services.Implementations;

public class ServiceCatalogService(AppDbContext db) : IServiceCatalogService
{
    public async Task<IReadOnlyList<ServiceItemDto>> GetAllAsync(
        int? clinicId = null,
        bool onlyActive = true,
        CancellationToken ct = default)
    {
        var query = db.ClinicServices
            .AsNoTracking()
            .Include(s => s.Clinic)
            .AsQueryable();

        if (onlyActive)
            query = query.Where(s => s.IsActive && s.Clinic.IsActive);

        if (clinicId.HasValue)
            query = query.Where(s => s.ClinicId == clinicId.Value);

        return await query
            .OrderBy(s => s.Clinic.Name)
            .ThenBy(s => s.Name)
            .Select(s => ToDto(s))
            .ToListAsync(ct);
    }

    public async Task<ServiceItemDto?> GetByIdAsync(int id, bool onlyActive = false, CancellationToken ct = default)
    {
        var query = db.ClinicServices
            .AsNoTracking()
            .Include(s => s.Clinic)
            .AsQueryable();

        if (onlyActive)
            query = query.Where(s => s.IsActive && s.Clinic.IsActive);

        var service = await query.FirstOrDefaultAsync(s => s.Id == id, ct);
        return service is null ? null : ToDto(service);
    }

    public async Task<(bool Success, string? Error, ServiceItemDto? Data)> CreateAsync(
        CreateServiceItemDto dto,
        CancellationToken ct = default)
    {
        if (dto.DurationMinutes < 5 || dto.DurationMinutes > 480)
            return (false, "Hizmet süresi 5 ile 480 dakika arasında olmalıdır.", null);

        if (dto.Price < 0)
            return (false, "Hizmet ücreti negatif olamaz.", null);

        var clinic = await db.Clinics.AsNoTracking().FirstOrDefaultAsync(c => c.Id == dto.ClinicId, ct);
        if (clinic is null || !clinic.IsActive)
            return (false, "Geçerli ve aktif bir klinik seçilmelidir.", null);

        var service = new ClinicServiceItem
        {
            ClinicId = dto.ClinicId,
            Name = dto.Name.Trim(),
            Description = string.IsNullOrWhiteSpace(dto.Description) ? null : dto.Description.Trim(),
            DurationMinutes = dto.DurationMinutes,
            Price = decimal.Round(dto.Price, 2),
            IsActive = true
        };

        db.ClinicServices.Add(service);
        await db.SaveChangesAsync(ct);

        service.Clinic = clinic;
        return (true, null, ToDto(service));
    }

    public async Task<(bool Success, string? Error, ServiceItemDto? Data)> UpdateAsync(
        UpdateServiceItemDto dto,
        CancellationToken ct = default)
    {
        if (dto.DurationMinutes < 5 || dto.DurationMinutes > 480)
            return (false, "Hizmet süresi 5 ile 480 dakika arasında olmalıdır.", null);

        if (dto.Price < 0)
            return (false, "Hizmet ücreti negatif olamaz.", null);

        var service = await db.ClinicServices
            .Include(s => s.VeterinarianServices)
            .FirstOrDefaultAsync(s => s.Id == dto.Id, ct);

        if (service is null)
            return (false, "Hizmet bulunamadı.", null);

        var clinic = await db.Clinics.AsNoTracking().FirstOrDefaultAsync(c => c.Id == dto.ClinicId, ct);
        if (clinic is null || (service.ClinicId != dto.ClinicId && !clinic.IsActive))
            return (false, "Geçerli bir klinik seçilmelidir.", null);

        if (service.ClinicId != dto.ClinicId && service.VeterinarianServices.Count > 0)
            db.VeterinarianServices.RemoveRange(service.VeterinarianServices);

        service.ClinicId = dto.ClinicId;
        service.Name = dto.Name.Trim();
        service.Description = string.IsNullOrWhiteSpace(dto.Description) ? null : dto.Description.Trim();
        service.DurationMinutes = dto.DurationMinutes;
        service.Price = decimal.Round(dto.Price, 2);
        service.IsActive = dto.IsActive;

        await db.SaveChangesAsync(ct);

        service.Clinic = clinic;
        return (true, null, ToDto(service));
    }

    public async Task<(bool Success, string? Error)> DeleteAsync(int id, CancellationToken ct = default)
    {
        var service = await db.ClinicServices.FirstOrDefaultAsync(s => s.Id == id, ct);
        if (service is null)
            return (false, "Hizmet bulunamadı.");

        service.IsActive = false;
        await db.SaveChangesAsync(ct);
        return (true, null);
    }

    private static ServiceItemDto ToDto(ClinicServiceItem s) =>
        new(s.Id, s.ClinicId, s.Clinic.Name, s.Name, s.Description, s.DurationMinutes, s.Price, s.IsActive);
}
