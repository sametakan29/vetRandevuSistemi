using Microsoft.EntityFrameworkCore;
using VetRandevuSistemi.Data;
using VetRandevuSistemi.Models.Constants;
using VetRandevuSistemi.Models.DTOs;
using VetRandevuSistemi.Models.Entities;
using VetRandevuSistemi.Services.Interfaces;

namespace VetRandevuSistemi.Services.Implementations;

public class AppointmentService(AppDbContext db) : IAppointmentService
{
    private static readonly AppointmentStatus[] BlockingStatuses =
    [
        AppointmentStatus.Pending,
        AppointmentStatus.Approved,
        AppointmentStatus.Completed
    ];

    public async Task<IReadOnlyList<AppointmentDto>> GetAllAsync(
        string? ownerUserId = null,
        int? veterinarianId = null,
        int? clinicId = null,
        AppointmentStatus? status = null,
        DateOnly? fromDate = null,
        DateOnly? toDate = null,
        CancellationToken ct = default)
    {
        var query = BaseQuery();

        if (!string.IsNullOrWhiteSpace(ownerUserId))
            query = query.Where(a => a.Pet.OwnerId == ownerUserId);

        if (veterinarianId.HasValue)
            query = query.Where(a => a.VeterinarianId == veterinarianId.Value);

        if (clinicId.HasValue)
            query = query.Where(a => a.ClinicId == clinicId.Value);

        if (status.HasValue)
            query = query.Where(a => a.Status == status.Value);

        if (fromDate.HasValue)
            query = query.Where(a => a.AppointmentDate >= fromDate.Value);

        if (toDate.HasValue)
            query = query.Where(a => a.AppointmentDate <= toDate.Value);

        var list = await query
            .OrderByDescending(a => a.AppointmentDate)
            .ThenByDescending(a => a.StartTime)
            .ToListAsync(ct);

        return list.Select(ToDto).ToList();
    }

    public async Task<(OperationStatus Status, AppointmentDto? Data)> GetByIdAsync(
        int id,
        string? actingOwnerUserId = null,
        int? actingVeterinarianId = null,
        CancellationToken ct = default)
    {
        var appointment = await BaseQuery().FirstOrDefaultAsync(a => a.Id == id, ct);
        if (appointment is null)
            return (OperationStatus.NotFound, null);

        if (actingOwnerUserId is not null && appointment.Pet.OwnerId != actingOwnerUserId)
            return (OperationStatus.Forbidden, null);

        if (actingVeterinarianId.HasValue && appointment.VeterinarianId != actingVeterinarianId.Value)
            return (OperationStatus.Forbidden, null);

        return (OperationStatus.Ok, ToDto(appointment));
    }

    public async Task<(OperationStatus Status, string? Error, ServiceAvailabilityResultDto? Data)> GetAvailableSlotsAsync(
        int serviceId,
        DateOnly date,
        int? veterinarianId = null,
        CancellationToken ct = default)
    {
        if (serviceId <= 0)
            return (OperationStatus.BadRequest, "Geçerli bir hizmet seçilmelidir.", null);

        if (veterinarianId is <= 0)
            return (OperationStatus.BadRequest, "Geçerli bir veteriner hekim seçilmelidir.", null);

        var today = DateOnly.FromDateTime(DateTime.Today);
        if (date < today)
            return (OperationStatus.BadRequest, "Geçmiş bir tarih için uygun saat sorgulanamaz.", null);

        var service = await db.ClinicServices
            .AsNoTracking()
            .Include(s => s.Clinic)
            .FirstOrDefaultAsync(s => s.Id == serviceId && s.IsActive && s.Clinic.IsActive, ct);

        if (service is null)
            return (OperationStatus.NotFound, "Aktif hizmet bulunamadı.", null);

        var vetsQuery = db.Veterinarians
            .AsNoTracking()
            .Include(v => v.Clinic)
            .Include(v => v.Availabilities)
            .Where(v =>
                v.IsActive &&
                v.ClinicId == service.ClinicId &&
                v.VeterinarianServices.Any(vs => vs.ClinicServiceItemId == service.Id));

        if (veterinarianId.HasValue)
            vetsQuery = vetsQuery.Where(v => v.Id == veterinarianId.Value);

        var vets = await vetsQuery.OrderBy(v => v.FullName).ToListAsync(ct);

        var vetIds = vets.Select(v => v.Id).ToList();
        var blockingAppointments = await db.Appointments
            .AsNoTracking()
            .Where(a =>
                vetIds.Contains(a.VeterinarianId) &&
                a.AppointmentDate == date &&
                BlockingStatuses.Contains(a.Status))
            .Select(a => new { a.VeterinarianId, a.StartTime, a.EndTime })
            .ToListAsync(ct);

        var nowTime = TimeOnly.FromDateTime(DateTime.Now);
        var duration = TimeSpan.FromMinutes(service.DurationMinutes);
        var stepMinutes = service.DurationMinutes % 30 == 0 ? 30 : 15;
        var step = TimeSpan.FromMinutes(stepMinutes);

        var vetResults = new List<VetAvailableSlotsDto>();
        foreach (var vet in vets)
        {
            var dayAvailabilities = vet.Availabilities
                .Where(a => a.DayOfWeek == date.DayOfWeek)
                .OrderBy(a => a.StartTime)
                .ToList();

            var vetBookings = blockingAppointments
                .Where(b => b.VeterinarianId == vet.Id)
                .ToList();

            var slots = new List<AvailableSlotDto>();
            foreach (var avail in dayAvailabilities)
            {
                var cursor = avail.StartTime.ToTimeSpan();
                var availEnd = avail.EndTime.ToTimeSpan();

                while (cursor + duration <= availEnd)
                {
                    var slotStart = TimeOnly.FromTimeSpan(cursor);
                    var slotEnd = TimeOnly.FromTimeSpan(cursor + duration);

                    var isPastToday = date == today && slotStart <= nowTime;
                    if (!isPastToday)
                    {
                        var hasConflict = vetBookings.Any(b => b.StartTime < slotEnd && slotStart < b.EndTime);
                        if (!hasConflict)
                            slots.Add(new AvailableSlotDto(slotStart.ToString("HH:mm"), slotEnd.ToString("HH:mm")));
                    }

                    cursor += step;
                }
            }

            if (slots.Count > 0)
            {
                vetResults.Add(new VetAvailableSlotsDto(
                    vet.Id,
                    vet.FullName,
                    vet.Specialties,
                    vet.ClinicId,
                    vet.Clinic.Name,
                    slots));
            }
        }

        var result = new ServiceAvailabilityResultDto(
            service.Id,
            service.Name,
            service.DurationMinutes,
            service.Price,
            service.ClinicId,
            service.Clinic.Name,
            date,
            vetResults);

        return (OperationStatus.Ok, null, result);
    }

    public async Task<(OperationStatus Status, string? Error, AppointmentDto? Data)> CreateAsync(
        CreateAppointmentDto dto,
        string? actingOwnerUserId = null,
        CancellationToken ct = default)
    {
        var pet = await db.Pets
            .AsNoTracking()
            .Include(p => p.Owner)
            .FirstOrDefaultAsync(p => p.Id == dto.PetId && p.IsActive, ct);

        if (pet is null)
            return (OperationStatus.NotFound, "Aktif evcil hayvan kaydı bulunamadı.", null);

        if (actingOwnerUserId is not null && pet.OwnerId != actingOwnerUserId)
            return (OperationStatus.Forbidden, "Yalnızca kendi evcil hayvanlarınız için randevu oluşturabilirsiniz.", null);

        var service = await db.ClinicServices
            .AsNoTracking()
            .Include(s => s.Clinic)
            .FirstOrDefaultAsync(s => s.Id == dto.ServiceId && s.IsActive && s.Clinic.IsActive, ct);

        if (service is null)
            return (OperationStatus.NotFound, "Seçilen hizmet bulunamadı veya aktif değil.", null);

        var vet = await db.Veterinarians
            .AsNoTracking()
            .Include(v => v.VeterinarianServices)
            .Include(v => v.Availabilities)
            .FirstOrDefaultAsync(v => v.Id == dto.VeterinarianId && v.IsActive, ct);

        if (vet is null)
            return (OperationStatus.NotFound, "Seçilen veteriner hekim bulunamadı veya aktif değil.", null);

        if (vet.ClinicId != service.ClinicId)
            return (OperationStatus.BadRequest, "Seçilen veteriner hekim bu hizmetin verildiği klinikte görev yapmamaktadır.", null);

        if (!vet.VeterinarianServices.Any(vs => vs.ClinicServiceItemId == service.Id))
            return (OperationStatus.BadRequest, $"{vet.FullName} seçilen '{service.Name}' hizmetini vermemektedir.", null);

        var today = DateOnly.FromDateTime(DateTime.Today);
        if (dto.AppointmentDate < today)
            return (OperationStatus.BadRequest, "Geçmiş bir tarihe randevu alınamaz.", null);

        if (dto.AppointmentDate == today && dto.StartTime <= TimeOnly.FromDateTime(DateTime.Now))
            return (OperationStatus.BadRequest, "Bugün için geçmiş bir saate randevu alınamaz.", null);

        var endSpan = dto.StartTime.ToTimeSpan() + TimeSpan.FromMinutes(service.DurationMinutes);
        if (endSpan > service.Clinic.ClosingTime.ToTimeSpan() || dto.StartTime < service.Clinic.OpeningTime)
        {
            return (
                OperationStatus.BadRequest,
                $"Randevu saati ({service.DurationMinutes} dk) kliniğin çalışma saatleri ({service.Clinic.OpeningTime:HH:mm} - {service.Clinic.ClosingTime:HH:mm}) dışındadır.",
                null);
        }

        var endTime = TimeOnly.FromTimeSpan(endSpan);

        var coversSlot = vet.Availabilities.Any(a =>
            a.DayOfWeek == dto.AppointmentDate.DayOfWeek &&
            a.StartTime <= dto.StartTime &&
            a.EndTime >= endTime);

        if (!coversSlot)
        {
            var dayName = DayOfWeekHelper.ToTurkishName(dto.AppointmentDate.DayOfWeek);
            var dayRanges = vet.Availabilities
                .Where(a => a.DayOfWeek == dto.AppointmentDate.DayOfWeek)
                .OrderBy(a => a.StartTime)
                .Select(a => $"{a.StartTime:HH:mm}-{a.EndTime:HH:mm}")
                .ToList();

            var detail = dayRanges.Count > 0
                ? $"{vet.FullName} {dayName} günleri yalnızca {string.Join(", ", dayRanges)} saatleri arasında müsaittir."
                : $"{vet.FullName} {dayName} günleri çalışmamaktadır.";

            return (
                OperationStatus.BadRequest,
                $"Hekim seçilen saat aralığında ({dto.StartTime:HH:mm}-{endTime:HH:mm}) müsait değil. {detail}",
                null);
        }

        var vetConflict = await db.Appointments
            .AsNoTracking()
            .Where(a =>
                a.VeterinarianId == vet.Id &&
                a.AppointmentDate == dto.AppointmentDate &&
                BlockingStatuses.Contains(a.Status) &&
                a.StartTime < endTime &&
                dto.StartTime < a.EndTime)
            .OrderBy(a => a.StartTime)
            .FirstOrDefaultAsync(ct);

        if (vetConflict is not null)
        {
            return (
                OperationStatus.BadRequest,
                $"Çakışma tespit edildi: {vet.FullName} için {vetConflict.StartTime:HH:mm}-{vetConflict.EndTime:HH:mm} aralığında başka bir randevu mevcuttur ({service.DurationMinutes} dk hizmet süresi dikkate alınmıştır).",
                null);
        }

        var petConflict = await db.Appointments
            .AsNoTracking()
            .Where(a =>
                a.PetId == pet.Id &&
                a.AppointmentDate == dto.AppointmentDate &&
                BlockingStatuses.Contains(a.Status) &&
                a.StartTime < endTime &&
                dto.StartTime < a.EndTime)
            .OrderBy(a => a.StartTime)
            .FirstOrDefaultAsync(ct);

        if (petConflict is not null)
        {
            return (
                OperationStatus.BadRequest,
                $"{pet.Name} için {petConflict.StartTime:HH:mm}-{petConflict.EndTime:HH:mm} saatleri arasında zaten başka bir randevu bulunmaktadır.",
                null);
        }

        var appointment = new Appointment
        {
            ClinicId = service.ClinicId,
            PetId = pet.Id,
            VeterinarianId = vet.Id,
            ClinicServiceItemId = service.Id,
            AppointmentDate = dto.AppointmentDate,
            StartTime = dto.StartTime,
            EndTime = endTime,
            DurationMinutes = service.DurationMinutes,
            Price = service.Price,
            Status = AppointmentStatus.Pending,
            OwnerNotes = string.IsNullOrWhiteSpace(dto.OwnerNotes) ? null : dto.OwnerNotes.Trim(),
            CreatedAtUtc = DateTime.UtcNow
        };

        db.Appointments.Add(appointment);
        await db.SaveChangesAsync(ct);

        var created = await BaseQuery().FirstAsync(a => a.Id == appointment.Id, ct);
        return (OperationStatus.Ok, null, ToDto(created));
    }

    public async Task<(OperationStatus Status, string? Error, AppointmentDto? Data)> ApproveAsync(
        int id,
        int? actingVeterinarianId = null,
        CancellationToken ct = default)
    {
        var appointment = await db.Appointments.FirstOrDefaultAsync(a => a.Id == id, ct);
        if (appointment is null)
            return (OperationStatus.NotFound, "Randevu bulunamadı.", null);

        if (actingVeterinarianId.HasValue && appointment.VeterinarianId != actingVeterinarianId.Value)
            return (OperationStatus.Forbidden, "Yalnızca kendi randevularınızı onaylayabilirsiniz.", null);

        if (appointment.Status != AppointmentStatus.Pending)
            return (OperationStatus.BadRequest, "Yalnızca 'Bekliyor' durumundaki randevular onaylanabilir.", null);

        appointment.Status = AppointmentStatus.Approved;
        appointment.DecisionReason = null;
        appointment.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);

        var updated = await BaseQuery().FirstAsync(a => a.Id == appointment.Id, ct);
        return (OperationStatus.Ok, null, ToDto(updated));
    }

    public async Task<(OperationStatus Status, string? Error, AppointmentDto? Data)> RejectAsync(
        int id,
        string? reason,
        int? actingVeterinarianId = null,
        CancellationToken ct = default)
    {
        var appointment = await db.Appointments.FirstOrDefaultAsync(a => a.Id == id, ct);
        if (appointment is null)
            return (OperationStatus.NotFound, "Randevu bulunamadı.", null);

        if (actingVeterinarianId.HasValue && appointment.VeterinarianId != actingVeterinarianId.Value)
            return (OperationStatus.Forbidden, "Yalnızca kendi randevularınızı reddedebilirsiniz.", null);

        if (appointment.Status != AppointmentStatus.Pending)
            return (OperationStatus.BadRequest, "Yalnızca 'Bekliyor' durumundaki randevular reddedilebilir.", null);

        appointment.Status = AppointmentStatus.Rejected;
        appointment.DecisionReason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
        appointment.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);

        var updated = await BaseQuery().FirstAsync(a => a.Id == appointment.Id, ct);
        return (OperationStatus.Ok, null, ToDto(updated));
    }

    public async Task<(OperationStatus Status, string? Error, AppointmentDto? Data)> CompleteAsync(
        int id,
        string examinationNotes,
        int? actingVeterinarianId = null,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(examinationNotes))
            return (OperationStatus.BadRequest, "Tamamlanan randevu için muayene notu zorunludur.", null);

        var appointment = await db.Appointments.FirstOrDefaultAsync(a => a.Id == id, ct);
        if (appointment is null)
            return (OperationStatus.NotFound, "Randevu bulunamadı.", null);

        if (actingVeterinarianId.HasValue && appointment.VeterinarianId != actingVeterinarianId.Value)
            return (OperationStatus.Forbidden, "Yalnızca kendi randevularınız için muayene notu girebilirsiniz.", null);

        if (appointment.Status != AppointmentStatus.Approved && appointment.Status != AppointmentStatus.Completed)
            return (OperationStatus.BadRequest, "Muayene notu yalnızca onaylanmış veya tamamlanmış randevulara girilebilir.", null);

        appointment.Status = AppointmentStatus.Completed;
        appointment.ExaminationNotes = examinationNotes.Trim();
        appointment.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);

        var updated = await BaseQuery().FirstAsync(a => a.Id == appointment.Id, ct);
        return (OperationStatus.Ok, null, ToDto(updated));
    }

    public async Task<(OperationStatus Status, string? Error, AppointmentDto? Data)> CancelAsync(
        int id,
        string? reason,
        string? actingOwnerUserId = null,
        CancellationToken ct = default)
    {
        var appointment = await db.Appointments
            .Include(a => a.Pet)
            .FirstOrDefaultAsync(a => a.Id == id, ct);

        if (appointment is null)
            return (OperationStatus.NotFound, "Randevu bulunamadı.", null);

        if (actingOwnerUserId is not null && appointment.Pet.OwnerId != actingOwnerUserId)
            return (OperationStatus.Forbidden, "Yalnızca kendi evcil hayvanlarınızın randevularını iptal edebilirsiniz.", null);

        if (appointment.Status != AppointmentStatus.Pending && appointment.Status != AppointmentStatus.Approved)
            return (OperationStatus.BadRequest, "Yalnızca 'Bekliyor' veya 'Onaylandı' durumundaki randevular iptal edilebilir.", null);

        appointment.Status = AppointmentStatus.Cancelled;
        appointment.DecisionReason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
        appointment.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);

        var updated = await BaseQuery().FirstAsync(a => a.Id == appointment.Id, ct);
        return (OperationStatus.Ok, null, ToDto(updated));
    }

    public async Task<IReadOnlyList<ServiceRevenueReportItemDto>> GetServiceRevenueReportAsync(
        int? clinicId = null,
        DateOnly? fromDate = null,
        DateOnly? toDate = null,
        CancellationToken ct = default)
    {
        var query = db.Appointments
            .AsNoTracking()
            .AsQueryable();

        if (clinicId.HasValue)
            query = query.Where(a => a.ClinicId == clinicId.Value);

        if (fromDate.HasValue)
            query = query.Where(a => a.AppointmentDate >= fromDate.Value);

        if (toDate.HasValue)
            query = query.Where(a => a.AppointmentDate <= toDate.Value);

        var grouped = await query
            .GroupBy(a => new
            {
                a.ClinicServiceItemId,
                ServiceName = a.ClinicServiceItem.Name,
                ClinicName = a.Clinic.Name
            })
            .Select(g => new
            {
                g.Key.ClinicServiceItemId,
                g.Key.ServiceName,
                g.Key.ClinicName,
                TotalAppointments = g.Count(),
                PendingAppointments = g.Count(x => x.Status == AppointmentStatus.Pending),
                ApprovedAppointments = g.Count(x => x.Status == AppointmentStatus.Approved),
                CompletedAppointments = g.Count(x => x.Status == AppointmentStatus.Completed),
                RealizedRevenue = g.Sum(x => x.Status == AppointmentStatus.Completed ? x.Price : 0m),
                ExpectedRevenue = g.Sum(x =>
                    x.Status == AppointmentStatus.Approved || x.Status == AppointmentStatus.Completed
                        ? x.Price
                        : 0m)
            })
            .ToListAsync(ct);

        return grouped
            .Select(g => new ServiceRevenueReportItemDto(
                g.ClinicServiceItemId,
                g.ServiceName,
                g.ClinicName,
                g.TotalAppointments,
                g.PendingAppointments,
                g.ApprovedAppointments,
                g.CompletedAppointments,
                g.RealizedRevenue,
                g.ExpectedRevenue))
            .OrderByDescending(r => r.RealizedRevenue)
            .ThenByDescending(r => r.TotalAppointments)
            .ToList();
    }

    private IQueryable<Appointment> BaseQuery() =>
        db.Appointments
            .AsNoTracking()
            .Include(a => a.Clinic)
            .Include(a => a.Pet)
                .ThenInclude(p => p.Owner)
            .Include(a => a.Veterinarian)
            .Include(a => a.ClinicServiceItem);

    private static AppointmentDto ToDto(Appointment a) =>
        new(
            a.Id,
            a.ClinicId,
            a.Clinic.Name,
            a.PetId,
            a.Pet.Name,
            a.Pet.Species,
            a.Pet.Owner.FullName,
            a.Pet.Owner.Email ?? string.Empty,
            a.VeterinarianId,
            a.Veterinarian.FullName,
            a.ClinicServiceItemId,
            a.ClinicServiceItem.Name,
            a.AppointmentDate,
            a.StartTime.ToString("HH:mm"),
            a.EndTime.ToString("HH:mm"),
            a.DurationMinutes,
            a.Price,
            a.Status,
            AppointmentStatusHelper.ToTurkishName(a.Status),
            a.OwnerNotes,
            a.ExaminationNotes,
            a.DecisionReason,
            a.CreatedAtUtc);
}
