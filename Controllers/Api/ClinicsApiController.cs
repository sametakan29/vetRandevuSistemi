using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetRandevuSistemi.Models.Constants;
using VetRandevuSistemi.Models.DTOs;
using VetRandevuSistemi.Services.Interfaces;

namespace VetRandevuSistemi.Controllers.Api;

[ApiController]
[Route("api/clinics")]
public class ClinicsApiController(IClinicService clinicService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<ClinicDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ClinicDto>>> GetAll([FromQuery] bool onlyActive = true, CancellationToken ct = default)
    {
        var clinics = await clinicService.GetAllAsync(onlyActive, ct);
        return Ok(clinics);
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(ClinicDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ClinicDto>> GetById(int id, CancellationToken ct)
    {
        var clinic = await clinicService.GetByIdAsync(id, ct);
        return clinic is null ? NotFound(new { message = "Klinik bulunamadı." }) : Ok(clinic);
    }

    [HttpPost]
    [Authorize(Roles = RoleNames.Admin)]
    [ProducesResponseType(typeof(ClinicDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ClinicDto>> Create([FromBody] CreateClinicDto dto, CancellationToken ct)
    {
        var (success, error, data) = await clinicService.CreateAsync(dto, ct);
        if (!success)
            return BadRequest(new { message = error });

        return CreatedAtAction(nameof(GetById), new { id = data!.Id }, data);
    }
}
