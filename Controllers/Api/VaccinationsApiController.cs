using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetRandevuSistemi.Models.Constants;
using VetRandevuSistemi.Models.DTOs;
using VetRandevuSistemi.Services.Interfaces;

namespace VetRandevuSistemi.Controllers.Api;

[ApiController]
[Authorize]
[Route("api/pets/{petId:int}/vaccinations")]
public class VaccinationsApiController(IVaccinationService vaccinationService) : ControllerBase
{
    /// <summary>
    /// Bir evcil hayvanın aşı geçmişini ve yaklaşan aşılarını DTO olarak döndürür.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(PetVaccinationScheduleDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PetVaccinationScheduleDto>> GetSchedule(
        int petId,
        CancellationToken ct = default)
    {
        if (petId <= 0)
            return BadRequest(new { message = "Geçersiz evcil hayvan kimliği." });

        var isStaff = User.IsInRole(RoleNames.Admin) || User.IsInRole(RoleNames.Vet);
        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        var (status, schedule) = await vaccinationService.GetScheduleForPetAsync(
            petId,
            actingOwnerUserId: isStaff ? null : currentUserId,
            onlyActive: true,
            ct);

        return status switch
        {
            OperationStatus.Forbidden => Forbid(),
            OperationStatus.NotFound => NotFound(new { message = "Evcil hayvan bulunamadı." }),
            _ => Ok(schedule!)
        };
    }

    /// <summary>
    /// Bir evcil hayvanın yalnızca yaklaşan aşılarını DTO listesi olarak döndürür.
    /// </summary>
    [HttpGet("upcoming")]
    [ProducesResponseType(typeof(IReadOnlyList<VaccinationRecordDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<VaccinationRecordDto>>> GetUpcoming(
        int petId,
        CancellationToken ct = default)
    {
        if (petId <= 0)
            return BadRequest(new { message = "Geçersiz evcil hayvan kimliği." });

        var isStaff = User.IsInRole(RoleNames.Admin) || User.IsInRole(RoleNames.Vet);
        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        var (status, schedule) = await vaccinationService.GetScheduleForPetAsync(
            petId,
            actingOwnerUserId: isStaff ? null : currentUserId,
            onlyActive: true,
            ct);

        return status switch
        {
            OperationStatus.Forbidden => Forbid(),
            OperationStatus.NotFound => NotFound(new { message = "Evcil hayvan bulunamadı." }),
            _ => Ok(schedule!.UpcomingVaccinations)
        };
    }
}
