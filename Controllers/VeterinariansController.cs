using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetRandevuSistemi.Models.Constants;
using VetRandevuSistemi.Models.DTOs;
using VetRandevuSistemi.Models.ViewModels;
using VetRandevuSistemi.Services.Interfaces;

namespace VetRandevuSistemi.Controllers;

public class VeterinariansController(
    IVeterinarianService veterinarianService,
    IClinicService clinicService) : Controller
{
    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> Index(int? clinicId, string? specialty, CancellationToken ct)
    {
        var isAdmin = User.IsInRole(RoleNames.Admin);
        var clinics = await clinicService.GetAllAsync(onlyActive: !isAdmin, ct);
        var vets = await veterinarianService.GetAllAsync(
            clinicId,
            serviceId: null,
            specialty,
            onlyActive: !isAdmin,
            ct);

        int? currentVetId = null;
        if (User.IsInRole(RoleNames.Vet))
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!string.IsNullOrEmpty(userId))
                currentVetId = await veterinarianService.GetIdByUserIdAsync(userId, ct);
        }

        var vm = new VeterinarianListViewModel
        {
            SelectedClinicId = clinicId,
            SpecialtyQuery = specialty,
            Clinics = clinics
                .Select(c => new SelectListItem(c.Name, c.Id.ToString(), c.Id == clinicId))
                .ToList(),
            Veterinarians = vets,
            CurrentVetId = currentVetId
        };

        return View(vm);
    }

    [HttpGet]
    [Authorize(Roles = RoleNames.Vet)]
    public async Task<IActionResult> MyAvailability(CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
            return Forbid();

        var vetId = await veterinarianService.GetIdByUserIdAsync(userId, ct);
        if (!vetId.HasValue)
            return NotFound();

        return RedirectToAction(nameof(Availability), new { id = vetId.Value });
    }

    [HttpGet]
    [Authorize(Roles = RoleNames.Admin)]
    public async Task<IActionResult> Create(CancellationToken ct)
    {
        var vm = new CreateVeterinarianViewModel
        {
            Clinics = await BuildClinicSelectListAsync(onlyActive: true, null, ct)
        };
        return View(vm);
    }

    [HttpPost]
    [Authorize(Roles = RoleNames.Admin)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateVeterinarianViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            model.Clinics = await BuildClinicSelectListAsync(onlyActive: true, model.ClinicId, ct);
            return View(model);
        }

        var dto = new CreateVeterinarianDto(
            model.ClinicId,
            model.FullName,
            model.Email,
            model.Password,
            model.Specialties,
            model.Bio,
            model.SelectedServiceIds ?? []);

        var (success, error, _) = await veterinarianService.CreateAsync(dto, ct);
        if (!success)
        {
            ModelState.AddModelError(string.Empty, error ?? "Veteriner hekim eklenemedi.");
            model.Clinics = await BuildClinicSelectListAsync(onlyActive: true, model.ClinicId, ct);
            return View(model);
        }

        TempData["SuccessMessage"] = "Veteriner hekim ve giriş hesabı başarıyla oluşturuldu.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    [Authorize(Roles = RoleNames.Admin)]
    public async Task<IActionResult> Edit(int id, CancellationToken ct)
    {
        var vet = await veterinarianService.GetByIdAsync(id, onlyActive: false, ct);
        if (vet is null)
            return NotFound();

        var vm = new EditVeterinarianViewModel
        {
            Id = vet.Id,
            ClinicId = vet.ClinicId,
            Email = vet.Email,
            FullName = vet.FullName,
            Specialties = vet.Specialties,
            Bio = vet.Bio,
            IsActive = vet.IsActive,
            SelectedServiceIds = vet.Services.Select(s => s.Id).ToList(),
            Clinics = await BuildClinicSelectListAsync(onlyActive: false, vet.ClinicId, ct)
        };

        return View(vm);
    }

    [HttpPost]
    [Authorize(Roles = RoleNames.Admin)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, EditVeterinarianViewModel model, CancellationToken ct)
    {
        if (id != model.Id)
            return BadRequest();

        if (!ModelState.IsValid)
        {
            model.Clinics = await BuildClinicSelectListAsync(onlyActive: false, model.ClinicId, ct);
            return View(model);
        }

        var dto = new UpdateVeterinarianDto(
            model.Id,
            model.ClinicId,
            model.FullName,
            model.Specialties,
            model.Bio,
            model.IsActive,
            model.SelectedServiceIds ?? []);

        var (success, error, _) = await veterinarianService.UpdateAsync(dto, ct);
        if (!success)
        {
            ModelState.AddModelError(string.Empty, error ?? "Veteriner hekim güncellenemedi.");
            model.Clinics = await BuildClinicSelectListAsync(onlyActive: false, model.ClinicId, ct);
            return View(model);
        }

        TempData["SuccessMessage"] = "Veteriner hekim başarıyla güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Authorize(Roles = RoleNames.Admin)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var (success, error) = await veterinarianService.DeleteAsync(id, ct);
        if (!success)
            TempData["ErrorMessage"] = error ?? "Veteriner hekim pasife alınamadı.";
        else
            TempData["SuccessMessage"] = "Veteriner hekim pasife alındı ve hesabı kilitlendi.";

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    [Authorize(Roles = $"{RoleNames.Admin},{RoleNames.Vet}")]
    public async Task<IActionResult> Availability(int id, CancellationToken ct)
    {
        var vet = await veterinarianService.GetByIdAsync(id, onlyActive: false, ct);
        if (vet is null)
            return NotFound();

        if (!User.IsInRole(RoleNames.Admin))
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId) || !await veterinarianService.IsOwnedByUserAsync(id, userId, ct))
                return Forbid();
        }

        var vm = BuildAvailabilityPageViewModel(vet, new AddAvailabilityFormViewModel
        {
            VeterinarianId = vet.Id,
            DayOfWeek = DayOfWeek.Monday,
            StartTime = TimeOnly.Parse(vet.ClinicOpeningTime),
            EndTime = TimeOnly.Parse(vet.ClinicClosingTime)
        });

        return View(vm);
    }

    [HttpPost]
    [Authorize(Roles = $"{RoleNames.Admin},{RoleNames.Vet}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddAvailability([Bind(Prefix = "Form")] AddAvailabilityFormViewModel form, CancellationToken ct)
    {
        var isAdmin = User.IsInRole(RoleNames.Admin);
        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!isAdmin)
        {
            if (string.IsNullOrEmpty(currentUserId) || !await veterinarianService.IsOwnedByUserAsync(form.VeterinarianId, currentUserId, ct))
                return Forbid();
        }

        if (!ModelState.IsValid)
        {
            var vetForErrors = await veterinarianService.GetByIdAsync(form.VeterinarianId, onlyActive: false, ct);
            if (vetForErrors is null)
                return NotFound();

            return View(nameof(Availability), BuildAvailabilityPageViewModel(vetForErrors, form));
        }

        var dto = new CreateVetAvailabilityDto(
            form.VeterinarianId,
            form.DayOfWeek,
            form.StartTime,
            form.EndTime);

        var (status, error, _) = await veterinarianService.AddAvailabilityAsync(
            dto,
            actingVetUserId: isAdmin ? null : currentUserId,
            ct);

        switch (status)
        {
            case OperationStatus.Forbidden:
                return Forbid();
            case OperationStatus.NotFound:
                return NotFound();
            case OperationStatus.BadRequest:
            {
                ModelState.AddModelError(string.Empty, error ?? "Çalışma saati eklenemedi.");
                var vet = await veterinarianService.GetByIdAsync(form.VeterinarianId, onlyActive: false, ct);
                if (vet is null)
                    return NotFound();
                return View(nameof(Availability), BuildAvailabilityPageViewModel(vet, form));
            }
            default:
                TempData["SuccessMessage"] = "Çalışma saati başarıyla eklendi.";
                return RedirectToAction(nameof(Availability), new { id = form.VeterinarianId });
        }
    }

    [HttpPost]
    [Authorize(Roles = $"{RoleNames.Admin},{RoleNames.Vet}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteAvailability(int availabilityId, CancellationToken ct)
    {
        var isAdmin = User.IsInRole(RoleNames.Admin);
        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        var (status, error, vetId) = await veterinarianService.DeleteAvailabilityAsync(
            availabilityId,
            actingVetUserId: isAdmin ? null : currentUserId,
            ct);

        return status switch
        {
            OperationStatus.Forbidden => Forbid(),
            OperationStatus.NotFound => NotFound(),
            OperationStatus.Ok => RedirectAfterDelete(vetId!.Value),
            _ => BadRequest(error)
        };
    }

    private IActionResult RedirectAfterDelete(int vetId)
    {
        TempData["SuccessMessage"] = "Çalışma saati silindi.";
        return RedirectToAction(nameof(Availability), new { id = vetId });
    }

    private static VetAvailabilityPageViewModel BuildAvailabilityPageViewModel(
        VeterinarianDto vet,
        AddAvailabilityFormViewModel form)
    {
        return new VetAvailabilityPageViewModel
        {
            Veterinarian = vet,
            Form = form,
            Days = DayOfWeekHelper.OrderedDays
                .Select(d => new SelectListItem(DayOfWeekHelper.ToTurkishName(d), ((int)d).ToString(), d == form.DayOfWeek))
                .ToList()
        };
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
