using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetRandevuSistemi.Models.Constants;
using VetRandevuSistemi.Models.DTOs;
using VetRandevuSistemi.Services.Interfaces;

namespace VetRandevuSistemi.Controllers.Api;

[ApiController]
[Authorize(Roles = RoleNames.Admin)]
[Route("api/reports")]
public class ReportsApiController(IAppointmentService appointmentService) : ControllerBase
{
    /// <summary>
    /// Hizmet türüne göre randevu sayısı ve ciro raporunu (gerçekleşen &amp; beklenen) DTO olarak döndürür.
    /// </summary>
    [HttpGet("service-revenue")]
    [ProducesResponseType(typeof(ServiceRevenueReportDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<ServiceRevenueReportDto>> GetServiceRevenue(
        [FromQuery] int? clinicId = null,
        [FromQuery] DateOnly? fromDate = null,
        [FromQuery] DateOnly? toDate = null,
        CancellationToken ct = default)
    {
        if (clinicId is <= 0)
            return BadRequest(new { message = "Geçersiz klinik kimliği." });

        if (fromDate.HasValue && toDate.HasValue && fromDate.Value > toDate.Value)
            return BadRequest(new { message = "Başlangıç tarihi bitiş tarihinden büyük olamaz." });

        var items = await appointmentService.GetServiceRevenueReportAsync(clinicId, fromDate, toDate, ct);

        var response = new ServiceRevenueReportDto(
            clinicId,
            fromDate,
            toDate,
            items.Sum(i => i.TotalAppointments),
            items.Sum(i => i.PendingAppointments),
            items.Sum(i => i.ApprovedAppointments),
            items.Sum(i => i.CompletedAppointments),
            items.Sum(i => i.RealizedRevenue),
            items.Sum(i => i.ExpectedRevenue),
            items);

        return Ok(response);
    }
}
