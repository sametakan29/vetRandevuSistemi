using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetRandevuSistemi.Models.Constants;
using VetRandevuSistemi.Models.DTOs;
using VetRandevuSistemi.Models.ViewModels;
using VetRandevuSistemi.Services.Interfaces;

namespace VetRandevuSistemi.Controllers;

[Authorize]
public class VaccinationsController(
    IVaccinationService vaccinationService,
    IPetService petService) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(int? petId, bool onlyUpcoming = false, CancellationToken ct = default)
    {
        var isAdmin = User.IsInRole(RoleNames.Admin);
        var isVet = User.IsInRole(RoleNames.Vet);
        var isStaff = isAdmin || isVet;
        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!isStaff && petId.HasValue)
        {
            var (status, _) = await petService.GetByIdAsync(
                petId.Value,
                actingOwnerUserId: currentUserId,
                onlyActive: true,
                ct);

            if (status == OperationStatus.Forbidden)
                return Forbid();
            if (status == OperationStatus.NotFound)
                return NotFound();
        }

        var ownerFilter = isStaff ? null : currentUserId;
        var onlyActive = !isAdmin;

        var pets = await petService.GetAllAsync(ownerFilter, search: null, onlyActive, ct);
        var records = await vaccinationService.GetAllAsync(petId, ownerFilter, onlyUpcoming, onlyActive, ct);

        var vm = new VaccinationListViewModel
        {
            SelectedPetId = petId,
            OnlyUpcoming = onlyUpcoming,
            Pets = pets
                .Select(p => new SelectListItem(
                    isStaff ? $"{p.Name} ({p.Species} - {p.OwnerFullName})" : $"{p.Name} ({p.Species})",
                    p.Id.ToString(),
                    p.Id == petId))
                .ToList(),
            Records = records
        };

        return View(vm);
    }

    [HttpGet]
    [Authorize(Roles = $"{RoleNames.Admin},{RoleNames.Vet}")]
    public async Task<IActionResult> Create(int? petId, CancellationToken ct)
    {
        var vm = new VaccinationFormViewModel
        {
            PetId = petId ?? 0,
            Pets = await BuildPetSelectListAsync(onlyActive: true, petId, ct)
        };
        return View(vm);
    }

    [HttpPost]
    [Authorize(Roles = $"{RoleNames.Admin},{RoleNames.Vet}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(VaccinationFormViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            model.Pets = await BuildPetSelectListAsync(onlyActive: true, model.PetId, ct);
            return View(model);
        }

        var dto = new CreateVaccinationRecordDto(
            model.PetId,
            model.VaccineName,
            model.AdministeredDate,
            model.NextDueDate,
            model.Notes);

        var (success, error, _) = await vaccinationService.CreateAsync(dto, ct);
        if (!success)
        {
            ModelState.AddModelError(string.Empty, error ?? "Aşı kaydı eklenemedi.");
            model.Pets = await BuildPetSelectListAsync(onlyActive: true, model.PetId, ct);
            return View(model);
        }

        TempData["SuccessMessage"] = "Aşı kaydı başarıyla eklendi.";
        return RedirectToAction(nameof(Index), new { petId = model.PetId });
    }

    [HttpGet]
    [Authorize(Roles = $"{RoleNames.Admin},{RoleNames.Vet}")]
    public async Task<IActionResult> Edit(int id, CancellationToken ct)
    {
        var isAdmin = User.IsInRole(RoleNames.Admin);
        var (status, record) = await vaccinationService.GetByIdAsync(
            id,
            actingOwnerUserId: null,
            onlyActive: !isAdmin,
            ct);

        if (status == OperationStatus.NotFound || record is null)
            return NotFound();

        var vm = new VaccinationFormViewModel
        {
            Id = record.Id,
            PetId = record.PetId,
            VaccineName = record.VaccineName,
            AdministeredDate = record.AdministeredDate,
            NextDueDate = record.NextDueDate,
            Notes = record.Notes,
            IsActive = record.IsActive,
            Pets = await BuildPetSelectListAsync(onlyActive: !isAdmin, record.PetId, ct)
        };

        return View(vm);
    }

    [HttpPost]
    [Authorize(Roles = $"{RoleNames.Admin},{RoleNames.Vet}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, VaccinationFormViewModel model, CancellationToken ct)
    {
        if (id != model.Id)
            return BadRequest();

        var isAdmin = User.IsInRole(RoleNames.Admin);

        if (!ModelState.IsValid)
        {
            model.Pets = await BuildPetSelectListAsync(onlyActive: !isAdmin, model.PetId, ct);
            return View(model);
        }

        var dto = new UpdateVaccinationRecordDto(
            model.Id,
            model.PetId,
            model.VaccineName,
            model.AdministeredDate,
            model.NextDueDate,
            model.Notes,
            model.IsActive);

        var (status, error, _) = await vaccinationService.UpdateAsync(dto, allowIsActiveChange: isAdmin, ct);
        if (status == OperationStatus.NotFound)
            return NotFound();

        if (status == OperationStatus.BadRequest)
        {
            ModelState.AddModelError(string.Empty, error ?? "Aşı kaydı güncellenemedi.");
            model.Pets = await BuildPetSelectListAsync(onlyActive: !isAdmin, model.PetId, ct);
            return View(model);
        }

        TempData["SuccessMessage"] = "Aşı kaydı başarıyla güncellendi.";
        return RedirectToAction(nameof(Index), new { petId = model.PetId });
    }

    [HttpPost]
    [Authorize(Roles = $"{RoleNames.Admin},{RoleNames.Vet}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var (status, error) = await vaccinationService.DeleteAsync(id, ct);
        if (status == OperationStatus.NotFound)
            return NotFound();

        if (status == OperationStatus.Ok)
            TempData["SuccessMessage"] = "Aşı kaydı pasife alındı.";
        else
            TempData["ErrorMessage"] = error ?? "Aşı kaydı pasife alınamadı.";

        return RedirectToAction(nameof(Index));
    }

    private async Task<IReadOnlyList<SelectListItem>> BuildPetSelectListAsync(
        bool onlyActive,
        int? selectedPetId,
        CancellationToken ct)
    {
        var pets = await petService.GetAllAsync(ownerUserId: null, search: null, onlyActive, ct);
        return pets
            .Select(p => new SelectListItem(
                $"{p.Name} ({p.Species} - {p.OwnerFullName})",
                p.Id.ToString(),
                p.Id == selectedPetId))
            .ToList();
    }
}
