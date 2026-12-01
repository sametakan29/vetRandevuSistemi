using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetRandevuSistemi.Models.Constants;
using VetRandevuSistemi.Models.DTOs;
using VetRandevuSistemi.Models.ViewModels;
using VetRandevuSistemi.Services.Interfaces;

namespace VetRandevuSistemi.Controllers;

public class ServicesController(
    IServiceCatalogService serviceCatalogService,
    IClinicService clinicService) : Controller
{
    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> Index(int? clinicId, CancellationToken ct)
    {
        var isAdmin = User.IsInRole(RoleNames.Admin);
        var clinics = await clinicService.GetAllAsync(onlyActive: !isAdmin, ct);
        var services = await serviceCatalogService.GetAllAsync(clinicId, onlyActive: !isAdmin, ct);

        var vm = new ServiceListViewModel
        {
            SelectedClinicId = clinicId,
            Clinics = clinics
                .Select(c => new SelectListItem(c.Name, c.Id.ToString(), c.Id == clinicId))
                .ToList(),
            Services = services
        };

        return View(vm);
    }

    [HttpGet]
    [Authorize(Roles = RoleNames.Admin)]
    public async Task<IActionResult> Create(int? clinicId, CancellationToken ct)
    {
        var vm = new ServiceFormViewModel
        {
            ClinicId = clinicId ?? 0,
            Clinics = await BuildClinicSelectListAsync(onlyActive: true, clinicId, ct)
        };
        return View(vm);
    }

    [HttpPost]
    [Authorize(Roles = RoleNames.Admin)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ServiceFormViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            model.Clinics = await BuildClinicSelectListAsync(onlyActive: true, model.ClinicId, ct);
            return View(model);
        }

        var dto = new CreateServiceItemDto(
            model.ClinicId,
            model.Name,
            model.Description,
            model.DurationMinutes,
            model.Price);

        var (success, error, _) = await serviceCatalogService.CreateAsync(dto, ct);
        if (!success)
        {
            ModelState.AddModelError(string.Empty, error ?? "Hizmet eklenemedi.");
            model.Clinics = await BuildClinicSelectListAsync(onlyActive: true, model.ClinicId, ct);
            return View(model);
        }

        TempData["SuccessMessage"] = "Hizmet başarıyla eklendi.";
        return RedirectToAction(nameof(Index), new { clinicId = model.ClinicId });
    }

    [HttpGet]
    [Authorize(Roles = RoleNames.Admin)]
    public async Task<IActionResult> Edit(int id, CancellationToken ct)
    {
        var service = await serviceCatalogService.GetByIdAsync(id, onlyActive: false, ct);
        if (service is null)
            return NotFound();

        var vm = new ServiceFormViewModel
        {
            Id = service.Id,
            ClinicId = service.ClinicId,
            Name = service.Name,
            Description = service.Description,
            DurationMinutes = service.DurationMinutes,
            Price = service.Price,
            IsActive = service.IsActive,
            Clinics = await BuildClinicSelectListAsync(onlyActive: false, service.ClinicId, ct)
        };

        return View(vm);
    }

    [HttpPost]
    [Authorize(Roles = RoleNames.Admin)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ServiceFormViewModel model, CancellationToken ct)
    {
        if (id != model.Id)
            return BadRequest();

        if (!ModelState.IsValid)
        {
            model.Clinics = await BuildClinicSelectListAsync(onlyActive: false, model.ClinicId, ct);
            return View(model);
        }

        var dto = new UpdateServiceItemDto(
            model.Id,
            model.ClinicId,
            model.Name,
            model.Description,
            model.DurationMinutes,
            model.Price,
            model.IsActive);

        var (success, error, _) = await serviceCatalogService.UpdateAsync(dto, ct);
        if (!success)
        {
            ModelState.AddModelError(string.Empty, error ?? "Hizmet güncellenemedi.");
            model.Clinics = await BuildClinicSelectListAsync(onlyActive: false, model.ClinicId, ct);
            return View(model);
        }

        TempData["SuccessMessage"] = "Hizmet başarıyla güncellendi.";
        return RedirectToAction(nameof(Index), new { clinicId = model.ClinicId });
    }

    [HttpPost]
    [Authorize(Roles = RoleNames.Admin)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var (success, error) = await serviceCatalogService.DeleteAsync(id, ct);
        if (!success)
            TempData["ErrorMessage"] = error ?? "Hizmet pasife alınamadı.";
        else
            TempData["SuccessMessage"] = "Hizmet pasife alındı.";

        return RedirectToAction(nameof(Index));
    }

    private async Task<IReadOnlyList<SelectListItem>> BuildClinicSelectListAsync(
        bool onlyActive,
        int? selectedClinicId,
        CancellationToken ct)
    {
        var clinics = await clinicService.GetAllAsync(onlyActive, ct);
        return clinics
            .Select(c => new SelectListItem(
                c.IsActive ? c.Name : $"{c.Name} (Pasif)",
                c.Id.ToString(),
                c.Id == selectedClinicId))
            .ToList();
    }
}
