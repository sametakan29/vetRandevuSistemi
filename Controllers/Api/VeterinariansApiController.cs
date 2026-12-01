using Microsoft.AspNetCore.Mvc;
using VetRandevuSistemi.Models.DTOs;
using VetRandevuSistemi.Services.Interfaces;

namespace VetRandevuSistemi.Controllers.Api;

[ApiController]
[Route("api/veterinarians")]
public class VeterinariansApiController(IVeterinarianService veterinarianService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<VeterinarianDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IReadOnlyList<VeterinarianDto>>> GetAll(
        [FromQuery] int? clinicId = null,
        [FromQuery] int? serviceId = null,
        [FromQuery] string? specialty = null,
        CancellationToken ct = default)
    {
        if (clinicId is <= 0)
            return BadRequest(new { message = "Geçersiz klinik kimliği." });

        if (serviceId is <= 0)
            return BadRequest(new { message = "Geçersiz hizmet kimliği." });

        var vets = await veterinarianService.GetAllAsync(clinicId, serviceId, specialty, onlyActive: true, ct);
        return Ok(vets);
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(VeterinarianDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<VeterinarianDto>> GetById(int id, CancellationToken ct)
    {
        if (id <= 0)
            return BadRequest(new { message = "Geçersiz veteriner kimliği." });

        var vet = await veterinarianService.GetByIdAsync(id, onlyActive: true, ct);
        return vet is null ? NotFound(new { message = "Veteriner hekim bulunamadı." }) : Ok(vet);
    }
}
