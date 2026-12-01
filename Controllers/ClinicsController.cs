using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetRandevuSistemi.Models.Constants;
using VetRandevuSistemi.Models.DTOs;
using VetRandevuSistemi.Services.Interfaces;

namespace VetRandevuSistemi.Controllers;

public class ClinicsController(IClinicService clinicService) : Controller
{
    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var showAll = User.IsInRole(RoleNames.Admin);
        var clinics = await clinicService.GetAllAsync(onlyActive: !showAll, ct);
        return View(clinics);
    }

    [HttpGet]
    [Authorize(Roles = RoleNames.Admin)]
    public IActionResult Create() => View(new CreateClinicDto());

    [HttpPost]
    [Authorize(Roles = RoleNames.Admin)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateClinicDto model, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return View(model);

        var (success, error, _) = await clinicService.CreateAsync(model, ct);
        if (!success)
        {
            ModelState.AddModelError(string.Empty, error ?? "Klinik eklenemedi.");
            return View(model);
        }

        TempData["SuccessMessage"] = "Klinik başarıyla eklendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    [Authorize(Roles = RoleNames.Admin)]
    public async Task<IActionResult> Edit(int id, CancellationToken ct)
    {
        var clinic = await clinicService.GetByIdAsync(id, onlyActive: false, ct);
        if (clinic is null)
            return NotFound();

        var model = new UpdateClinicDto
        {
            Id = clinic.Id,
            Name = clinic.Name,
            Address = clinic.Address,
            Phone = clinic.Phone,
            OpeningTime = TimeOnly.Parse(clinic.OpeningTime),
            ClosingTime = TimeOnly.Parse(clinic.ClosingTime),
            IsActive = clinic.IsActive
        };

        return View(model);
    }

    [HttpPost]
    [Authorize(Roles = RoleNames.Admin)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, UpdateClinicDto model, CancellationToken ct)
    {
        if (id != model.Id)
            return BadRequest();

        if (!ModelState.IsValid)
            return View(model);

        var (success, error, _) = await clinicService.UpdateAsync(model, ct);
        if (!success)
        {
            ModelState.AddModelError(string.Empty, error ?? "Klinik güncellenemedi.");
            return View(model);
        }

        TempData["SuccessMessage"] = "Klinik başarıyla güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Authorize(Roles = RoleNames.Admin)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var (success, error) = await clinicService.DeleteAsync(id, ct);
        if (!success)
            TempData["ErrorMessage"] = error ?? "Klinik silinemedi.";
        else
            TempData["SuccessMessage"] = "Klinik silindi.";

        return RedirectToAction(nameof(Index));
    }
}
