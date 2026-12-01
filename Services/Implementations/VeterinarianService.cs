using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetRandevuSistemi.Data;
using VetRandevuSistemi.Models.Constants;
using VetRandevuSistemi.Models.DTOs;
using VetRandevuSistemi.Models.Entities;
using VetRandevuSistemi.Services.Interfaces;

namespace VetRandevuSistemi.Services.Implementations;

public class VeterinarianService(
    AppDbContext db,
    UserManager<ApplicationUser> userManager) : IVeterinarianService
{
    public async Task<IReadOnlyList<VeterinarianDto>> GetAllAsync(
        int? clinicId = null,
        int? serviceId = null,
        string? specialty = null,
        bool onlyActive = true,
        CancellationToken ct = default)
    {
        var query = db.Veterinarians
            .AsNoTracking()
            .Include(v => v.Clinic)
            .Include(v => v.User)
            .Include(v => v.VeterinarianServices)
                .ThenInclude(vs => vs.ClinicServiceItem)
            .Include(v => v.Availabilities)
            .AsQueryable();

        if (onlyActive)
            query = query.Where(v => v.IsActive && v.Clinic.IsActive);

        if (clinicId.HasValue)
            query = query.Where(v => v.ClinicId == clinicId.Value);

        if (serviceId.HasValue)
        {
            query = query.Where(v => v.VeterinarianServices.Any(vs =>
                vs.ClinicServiceItemId == serviceId.Value &&
                (!onlyActive || vs.ClinicServiceItem.IsActive)));
        }

        if (!string.IsNullOrWhiteSpace(specialty))
        {
            var pattern = $"%{specialty.Trim()}%";
            query = query.Where(v => EF.Functions.ILike(v.Specialties, pattern));
        }

        var vets = await query
            .OrderBy(v => v.Clinic.Name)
            .ThenBy(v => v.FullName)
            .ToListAsync(ct);

        return vets.Select(v => ToDto(v, onlyActive)).ToList();
    }

    public async Task<VeterinarianDto?> GetByIdAsync(int id, bool onlyActive = false, CancellationToken ct = default)
    {
        var query = db.Veterinarians
            .AsNoTracking()
            .Include(v => v.Clinic)
            .Include(v => v.User)
            .Include(v => v.VeterinarianServices)
                .ThenInclude(vs => vs.ClinicServiceItem)
            .Include(v => v.Availabilities)
            .AsQueryable();

        if (onlyActive)
            query = query.Where(v => v.IsActive && v.Clinic.IsActive);

        var vet = await query.FirstOrDefaultAsync(v => v.Id == id, ct);
        return vet is null ? null : ToDto(vet, onlyActive);
    }

    public async Task<int?> GetIdByUserIdAsync(string userId, CancellationToken ct = default)
    {
        return await db.Veterinarians
            .AsNoTracking()
            .Where(v => v.UserId == userId && v.IsActive)
            .Select(v => (int?)v.Id)
            .FirstOrDefaultAsync(ct);
    }

    public async Task<bool> IsOwnedByUserAsync(int veterinarianId, string userId, CancellationToken ct = default)
    {
        return await db.Veterinarians
            .AsNoTracking()
            .AnyAsync(v => v.Id == veterinarianId && v.UserId == userId, ct);
    }

    public async Task<(bool Success, string? Error, VeterinarianDto? Data)> CreateAsync(
        CreateVeterinarianDto dto,
        CancellationToken ct = default)
    {
        var clinic = await db.Clinics.AsNoTracking().FirstOrDefaultAsync(c => c.Id == dto.ClinicId, ct);
        if (clinic is null || !clinic.IsActive)
            return (false, "Geçerli ve aktif bir klinik seçilmelidir.", null);

        var distinctServiceIds = dto.ServiceIds.Distinct().ToList();
        if (distinctServiceIds.Count > 0)
        {
            var validCount = await db.ClinicServices.CountAsync(
                s => s.ClinicId == dto.ClinicId && s.IsActive && distinctServiceIds.Contains(s.Id),
                ct);

            if (validCount != distinctServiceIds.Count)
                return (false, "Seçilen hizmetlerden en az biri bu kliniğe ait değil veya pasif.", null);
        }

        var email = dto.Email.Trim();
        var fullName = dto.FullName.Trim();

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        try
        {
            var user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                FullName = fullName,
                EmailConfirmed = true
            };

            var createUserResult = await userManager.CreateAsync(user, dto.Password);
            if (!createUserResult.Succeeded)
            {
                await transaction.RollbackAsync(ct);
                var errors = string.Join(" ", createUserResult.Errors.Select(e => e.Description));
                return (false, errors, null);
            }

            var addRoleResult = await userManager.AddToRoleAsync(user, RoleNames.Vet);
            if (!addRoleResult.Succeeded)
            {
                await transaction.RollbackAsync(ct);
                var errors = string.Join(" ", addRoleResult.Errors.Select(e => e.Description));
                return (false, errors, null);
            }

            var vet = new Veterinarian
            {
                ClinicId = dto.ClinicId,
                UserId = user.Id,
                FullName = fullName,
                Specialties = dto.Specialties.Trim(),
                Bio = string.IsNullOrWhiteSpace(dto.Bio) ? null : dto.Bio.Trim(),
                IsActive = true
            };

            foreach (var serviceId in distinctServiceIds)
            {
                vet.VeterinarianServices.Add(new Models.Entities.VeterinarianService
                {
                    ClinicServiceItemId = serviceId
                });
            }

            db.Veterinarians.Add(vet);
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);

            var created = await GetByIdAsync(vet.Id, onlyActive: false, ct);
            return (true, null, created);
        }
        catch
        {
            await transaction.RollbackAsync(ct);
            throw;
        }
    }

    public async Task<(bool Success, string? Error, VeterinarianDto? Data)> UpdateAsync(
        UpdateVeterinarianDto dto,
        CancellationToken ct = default)
    {
        var vet = await db.Veterinarians
            .Include(v => v.User)
            .Include(v => v.VeterinarianServices)
            .Include(v => v.Availabilities)
            .FirstOrDefaultAsync(v => v.Id == dto.Id, ct);

        if (vet is null)
            return (false, "Veteriner hekim bulunamadı.", null);

        var clinicChanged = vet.ClinicId != dto.ClinicId;
        var targetClinic = await db.Clinics.AsNoTracking().FirstOrDefaultAsync(c => c.Id == dto.ClinicId, ct);
        if (targetClinic is null || (clinicChanged && !targetClinic.IsActive))
            return (false, "Geçerli ve aktif bir klinik seçilmelidir.", null);

        if (clinicChanged)
        {
            var hasIncompatibleHours = vet.Availabilities.Any(a =>
                a.StartTime < targetClinic.OpeningTime || a.EndTime > targetClinic.ClosingTime);

            if (hasIncompatibleHours)
            {
                return (
                    false,
                    $"Klinik değiştirilemedi: Hekimin mevcut çalışma saatleri yeni kliniğin çalışma saatleri ({targetClinic.OpeningTime:HH:mm} - {targetClinic.ClosingTime:HH:mm}) dışındadır. Önce uyumsuz müsaitlik kayıtlarını kaldırınız.",
                    null);
            }
        }

        var distinctServiceIds = dto.ServiceIds.Distinct().ToList();
        if (distinctServiceIds.Count > 0)
        {
            var validCount = await db.ClinicServices.CountAsync(
                s => s.ClinicId == dto.ClinicId && s.IsActive && distinctServiceIds.Contains(s.Id),
                ct);

            if (validCount != distinctServiceIds.Count)
                return (false, "Seçilen hizmetlerden en az biri hedef kliniğe ait değil veya pasif.", null);
        }

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        try
        {
            var fullName = dto.FullName.Trim();
            vet.ClinicId = dto.ClinicId;
            vet.FullName = fullName;
            vet.Specialties = dto.Specialties.Trim();
            vet.Bio = string.IsNullOrWhiteSpace(dto.Bio) ? null : dto.Bio.Trim();
            vet.IsActive = dto.IsActive;

            vet.VeterinarianServices.Clear();
            foreach (var serviceId in distinctServiceIds)
            {
                vet.VeterinarianServices.Add(new Models.Entities.VeterinarianService
                {
                    VeterinarianId = vet.Id,
                    ClinicServiceItemId = serviceId
                });
            }

            vet.User.FullName = fullName;
            if (!dto.IsActive)
            {
                vet.User.LockoutEnabled = true;
                vet.User.LockoutEnd = DateTimeOffset.MaxValue;
                var stampResult = await userManager.UpdateSecurityStampAsync(vet.User);
                if (!stampResult.Succeeded)
                {
                    await transaction.RollbackAsync(ct);
                    return (false, "Kullanıcı hesabı kilitlenemedi.", null);
                }
            }
            else if (vet.User.LockoutEnd.HasValue)
            {
                vet.User.LockoutEnd = null;
            }

            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);

            var updated = await GetByIdAsync(vet.Id, onlyActive: false, ct);
            return (true, null, updated);
        }
        catch
        {
            await transaction.RollbackAsync(ct);
            throw;
        }
    }

    public async Task<(bool Success, string? Error)> DeleteAsync(int id, CancellationToken ct = default)
    {
        var vet = await db.Veterinarians
            .Include(v => v.User)
            .FirstOrDefaultAsync(v => v.Id == id, ct);

        if (vet is null)
            return (false, "Veteriner hekim bulunamadı.");

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        try
        {
            vet.IsActive = false;
            vet.User.LockoutEnabled = true;
            vet.User.LockoutEnd = DateTimeOffset.MaxValue;

            var stampResult = await userManager.UpdateSecurityStampAsync(vet.User);
            if (!stampResult.Succeeded)
            {
                await transaction.RollbackAsync(ct);
                return (false, "Hekim hesabı kilitlenemedi.");
            }

            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
            return (true, null);
        }
        catch
        {
            await transaction.RollbackAsync(ct);
            throw;
        }
    }

    public async Task<(OperationStatus Status, string? Error, VetAvailabilityDto? Data)> AddAvailabilityAsync(
        CreateVetAvailabilityDto dto,
        string? actingVetUserId = null,
        CancellationToken ct = default)
    {
        var vet = await db.Veterinarians
            .Include(v => v.Clinic)
            .Include(v => v.Availabilities)
            .FirstOrDefaultAsync(v => v.Id == dto.VeterinarianId, ct);

        if (vet is null)
            return (OperationStatus.NotFound, "Veteriner hekim bulunamadı.", null);

        if (actingVetUserId is not null && vet.UserId != actingVetUserId)
            return (OperationStatus.Forbidden, "Yalnızca kendi çalışma saatlerinizi yönetebilirsiniz.", null);

        if (!vet.IsActive)
            return (OperationStatus.BadRequest, "Pasif durumdaki hekim için çalışma saati eklenemez.", null);

        if (dto.EndTime <= dto.StartTime)
            return (OperationStatus.BadRequest, "Bitiş saati başlangıç saatinden sonra olmalıdır.", null);

        if (dto.StartTime < vet.Clinic.OpeningTime || dto.EndTime > vet.Clinic.ClosingTime)
        {
            return (
                OperationStatus.BadRequest,
                $"Çalışma saati kliniğin çalışma saatleri ({vet.Clinic.OpeningTime:HH:mm} - {vet.Clinic.ClosingTime:HH:mm}) içinde olmalıdır.",
                null);
        }

        var hasOverlap = vet.Availabilities.Any(a =>
            a.DayOfWeek == dto.DayOfWeek &&
            a.StartTime < dto.EndTime &&
            dto.StartTime < a.EndTime);

        if (hasOverlap)
            return (OperationStatus.BadRequest, "Seçilen saat aralığı bu gündeki mevcut bir çalışma saatiyle çakışmaktadır.", null);

        var availability = new VetAvailability
        {
            VeterinarianId = vet.Id,
            DayOfWeek = dto.DayOfWeek,
            StartTime = dto.StartTime,
            EndTime = dto.EndTime
        };

        db.VetAvailabilities.Add(availability);
        await db.SaveChangesAsync(ct);

        return (OperationStatus.Ok, null, ToAvailabilityDto(availability));
    }

    public async Task<(OperationStatus Status, string? Error, int? VeterinarianId)> DeleteAvailabilityAsync(
        int availabilityId,
        string? actingVetUserId = null,
        CancellationToken ct = default)
    {
        var availability = await db.VetAvailabilities
            .Include(a => a.Veterinarian)
            .FirstOrDefaultAsync(a => a.Id == availabilityId, ct);

        if (availability is null)
            return (OperationStatus.NotFound, "Çalışma saati kaydı bulunamadı.", null);

        if (actingVetUserId is not null && availability.Veterinarian.UserId != actingVetUserId)
            return (OperationStatus.Forbidden, "Yalnızca kendi çalışma saatlerinizi silebilirsiniz.", null);

        var vetId = availability.VeterinarianId;
        db.VetAvailabilities.Remove(availability);
        await db.SaveChangesAsync(ct);

        return (OperationStatus.Ok, null, vetId);
    }

    private static VeterinarianDto ToDto(Veterinarian v, bool onlyActiveServices)
    {
        var services = v.VeterinarianServices
            .Select(vs => vs.ClinicServiceItem)
            .Where(s => !onlyActiveServices || s.IsActive)
            .OrderBy(s => s.Name)
            .Select(s => new VetServiceSummaryDto(s.Id, s.Name, s.DurationMinutes, s.Price))
            .ToList();

        var availabilities = v.Availabilities
            .OrderBy(a => DayOfWeekHelper.GetSortOrder(a.DayOfWeek))
            .ThenBy(a => a.StartTime)
            .Select(ToAvailabilityDto)
            .ToList();

        return new VeterinarianDto(
            v.Id,
            v.ClinicId,
            v.Clinic.Name,
            v.Clinic.OpeningTime.ToString("HH:mm"),
            v.Clinic.ClosingTime.ToString("HH:mm"),
            v.User.Email ?? string.Empty,
            v.FullName,
            v.Specialties,
            v.Bio,
            v.IsActive,
            services,
            availabilities);
    }

    private static VetAvailabilityDto ToAvailabilityDto(VetAvailability a) =>
        new(
            a.Id,
            a.VeterinarianId,
            a.DayOfWeek,
            DayOfWeekHelper.ToTurkishName(a.DayOfWeek),
            a.StartTime.ToString("HH:mm"),
            a.EndTime.ToString("HH:mm"));
}
