using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetRandevuSistemi.Models.Constants;
using VetRandevuSistemi.Models.DTOs;
using VetRandevuSistemi.Models.Entities;
using VetRandevuSistemi.Services.Interfaces;

namespace VetRandevuSistemi.Controllers.Api;

[ApiController]
[Route("api/appointments")]
public class AppointmentsApiController(
    IAppointmentService appointmentService,
    IVeterinarianService veterinarianService) : ControllerBase
{
    /// <summary>
    /// Belirli bir tarihte, seçilen hizmet için müsait veteriner hekimleri ve boş randevu saatlerini döndürür.
    /// </summary>
    [HttpGet("available-vets")]
    [ProducesResponseType(typeof(ServiceAvailabilityResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ServiceAvailabilityResultDto>> GetAvailableVets(
        [FromQuery] int serviceId,
        [FromQuery] DateOnly? date,
        [FromQuery] int? veterinarianId = null,
        CancellationToken ct = default)
    {
        if (serviceId <= 0)
            return BadRequest(new { message = "Geçerli bir hizmet kimliği (serviceId) girilmelidir." });

        if (!date.HasValue)
            return BadRequest(new { message = "Tarih parametresi (date=yyyy-MM-dd) zorunludur." });

        if (veterinarianId is <= 0)
            return BadRequest(new { message = "Geçersiz veteriner kimliği." });

        var (status, error, data) = await appointmentService.GetAvailableSlotsAsync(
            serviceId,
            date.Value,
            veterinarianId,
            ct);

        return status switch
        {
            OperationStatus.BadRequest => BadRequest(new { message = error }),
            OperationStatus.NotFound => NotFound(new { message = error }),
            _ => Ok(data!)
        };
    }

    /// <summary>
    /// Oturum açmış kullanıcının yetkisine göre filtrelenmiş randevu listesini DTO olarak döndürür.
    /// </summary>
    [HttpGet]
    [Authorize]
    [ProducesResponseType(typeof(IReadOnlyList<AppointmentDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IReadOnlyList<AppointmentDto>>> GetAll(
        [FromQuery] int? clinicId = null,
        [FromQuery] AppointmentStatus? status = null,
        [FromQuery] DateOnly? fromDate = null,
        [FromQuery] DateOnly? toDate = null,
        CancellationToken ct = default)
    {
        if (clinicId is <= 0)
            return BadRequest(new { message = "Geçersiz klinik kimliği." });

        if (fromDate.HasValue && toDate.HasValue && fromDate.Value > toDate.Value)
            return BadRequest(new { message = "Başlangıç tarihi bitiş tarihinden büyük olamaz." });

        string? ownerUserId = null;
        int? veterinarianId = null;

        if (!User.IsInRole(RoleNames.Admin))
        {
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            if (User.IsInRole(RoleNames.Vet))
            {
                veterinarianId = await veterinarianService.GetIdByUserIdAsync(currentUserId, ct);
                if (!veterinarianId.HasValue)
                    return Ok(Array.Empty<AppointmentDto>());
            }
            else
            {
                ownerUserId = currentUserId;
            }
        }

        var items = await appointmentService.GetAllAsync(
            ownerUserId,
            veterinarianId,
            clinicId,
            status,
            fromDate,
            toDate,
            ct);

        return Ok(items);
    }

    /// <summary>
    /// Tek bir randevunun detayını rol/sahiplik kontrolü (IDOR) ile DTO olarak döndürür.
    /// </summary>
    [HttpGet("{id:int}")]
    [Authorize]
    [ProducesResponseType(typeof(AppointmentDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AppointmentDto>> GetById(int id, CancellationToken ct = default)
    {
        if (id <= 0)
            return BadRequest(new { message = "Geçersiz randevu kimliği." });

        string? actingOwnerUserId = null;
        int? actingVeterinarianId = null;

        if (!User.IsInRole(RoleNames.Admin))
        {
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            if (User.IsInRole(RoleNames.Vet))
            {
                actingVeterinarianId = await veterinarianService.GetIdByUserIdAsync(currentUserId, ct);
                if (!actingVeterinarianId.HasValue)
                    return Forbid();
            }
            else
            {
                actingOwnerUserId = currentUserId;
            }
        }

        var (status, data) = await appointmentService.GetByIdAsync(
            id,
            actingOwnerUserId,
            actingVeterinarianId,
            ct);

        return status switch
        {
            OperationStatus.Forbidden => Forbid(),
            OperationStatus.NotFound => NotFound(new { message = "Randevu bulunamadı." }),
            _ => Ok(data!)
        };
    }
}
