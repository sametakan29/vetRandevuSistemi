using Microsoft.AspNetCore.Mvc;
using VetRandevuSistemi.Models.DTOs;
using VetRandevuSistemi.Services.Interfaces;

namespace VetRandevuSistemi.Controllers.Api;

[ApiController]
[Route("api/services")]
public class ServicesApiController(IServiceCatalogService serviceCatalogService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<ServiceItemDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IReadOnlyList<ServiceItemDto>>> GetAll(
        [FromQuery] int? clinicId = null,
        CancellationToken ct = default)
    {
        if (clinicId is <= 0)
            return BadRequest(new { message = "Geçersiz klinik kimliği." });

        var services = await serviceCatalogService.GetAllAsync(clinicId, onlyActive: true, ct);
        return Ok(services);
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(ServiceItemDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ServiceItemDto>> GetById(int id, CancellationToken ct)
    {
        if (id <= 0)
            return BadRequest(new { message = "Geçersiz hizmet kimliği." });

        var service = await serviceCatalogService.GetByIdAsync(id, onlyActive: true, ct);
        return service is null ? NotFound(new { message = "Hizmet bulunamadı." }) : Ok(service);
    }
}
