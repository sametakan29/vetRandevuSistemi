using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetRandevuSistemi.Models.Constants;
using VetRandevuSistemi.Models.DTOs;
using VetRandevuSistemi.Models.Entities;
using VetRandevuSistemi.Models.ViewModels;
using VetRandevuSistemi.Services.Interfaces;

namespace VetRandevuSistemi.Controllers;

[Authorize]
public class AppointmentsController(
    IAppointmentService appointmentService,
    IClinicService clinicService,
    IPetService petService,
    IVeterinarianService veterinarianService) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(AppointmentStatus? status, CancellationToken ct)
    {
        var isAdmin = User.IsInRole(RoleNames.Admin);
        var isVet = User.IsInRole(RoleNames.Vet);
        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        string? ownerFilter = null;
        int? vetFilter = null;

        if (isVet && !isAdmin)
        {
            vetFilter = string.IsNullOrEmpty(currentUserId)
                ? -1
                : (await veterinarianService.GetIdByUserIdAsync(currentUserId, ct) ?? -1);
        }
        else if (!isAdmin)
        {
            ownerFilter = currentUserId;
        }

        var appointments = await appointmentService.GetAllAsync(
            ownerUserId: ownerFilter,
            veterinarianId: vetFilter,
            clinicId: null,
            status: status,
            fromDate: null,
            toDate: null,
            ct);

        var vm = new AppointmentListViewModel
        {
            SelectedStatus = status,
            Statuses = Enum.GetValues<AppointmentStatus>()
                .Select(s => new SelectListItem(
                    AppointmentStatusHelper.ToTurkishName(s),
                    ((int)s).ToString(),
                    status == s))
                .ToList(),
            Appointments = appointments
        };

        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken ct)
    {
        var isAdmin = User.IsInRole(RoleNames.Admin);
        var isVet = User.IsInRole(RoleNames.Vet);
        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        string? actingOwnerUserId = null;
        int? actingVetId = null;

        if (isVet && !isAdmin)
        {
            actingVetId = string.IsNullOrEmpty(currentUserId)
                ? -1
                : (await veterinarianService.GetIdByUserIdAsync(currentUserId, ct) ?? -1);
        }
        else if (!isAdmin)
        {
            actingOwnerUserId = currentUserId;
        }

        var (status, appointment) = await appointmentService.GetByIdAsync(
            id,
            actingOwnerUserId,
            actingVetId,
            ct);

        return status switch
        {
            OperationStatus.Forbidden => Forbid(),
            OperationStatus.NotFound => NotFound(),
            _ => View(appointment!)
        };
    }

    [HttpGet]
    [Authorize(Roles = $"{RoleNames.Member},{RoleNames.Admin}")]
    public async Task<IActionResult> Create(int? petId, CancellationToken ct)
    {
        var vm = new CreateAppointmentViewModel
        {
            PetId = petId ?? 0
        };

        await PopulateCreateLookupsAsync(vm, ct);
        return View(vm);
    }

    [HttpPost]
    [Authorize(Roles = $"{RoleNames.Member},{RoleNames.Admin}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateAppointmentViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            await PopulateCreateLookupsAsync(model, ct);
            return View(model);
        }

        var isAdmin = User.IsInRole(RoleNames.Admin);
        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        var dto = new CreateAppointmentDto(
            model.PetId,
            model.ServiceId,
            model.VeterinarianId,
            model.AppointmentDate,
            model.StartTime,
            model.OwnerNotes);

        var (status, error, data) = await appointmentService.CreateAsync(
            dto,
            actingOwnerUserId: isAdmin ? null : currentUserId,
            ct);

        if (status == OperationStatus.Forbidden)
            return Forbid();

        if (status != OperationStatus.Ok || data is null)
        {
            ModelState.AddModelError(string.Empty, error ?? "Randevu oluşturulamadı.");
            await PopulateCreateLookupsAsync(model, ct);
            return View(model);
        }

        TempData["SuccessMessage"] = "Randevunuz 'Bekliyor' durumunda oluşturuldu. Veteriner veya yönetici onayı beklenmektedir.";
        return RedirectToAction(nameof(Details), new { id = data.Id });
    }

    [HttpGet]
    [Authorize(Roles = $"{RoleNames.Member},{RoleNames.Admin}")]
    public async Task<IActionResult> AvailableSlots(int serviceId, DateOnly date, int? veterinarianId, CancellationToken ct)
    {
        var (status, error, data) = await appointmentService.GetAvailableSlotsAsync(serviceId, date, veterinarianId, ct);

        return status switch
        {
            OperationStatus.BadRequest => BadRequest(new { message = error }),
            OperationStatus.NotFound => NotFound(new { message = error }),
            _ => Ok(data)
        };
    }

    [HttpPost]
    [Authorize(Roles = $"{RoleNames.Member},{RoleNames.Admin}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id, string? reason, CancellationToken ct)
    {
        var isAdmin = User.IsInRole(RoleNames.Admin);
        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        var (status, error, _) = await appointmentService.CancelAsync(
            id,
            reason,
            actingOwnerUserId: isAdmin ? null : currentUserId,
            ct);

        if (status == OperationStatus.Forbidden)
            return Forbid();
        if (status == OperationStatus.NotFound)
            return NotFound();

        if (status == OperationStatus.Ok)
            TempData["SuccessMessage"] = "Randevu iptal edildi.";
        else
            TempData["ErrorMessage"] = error ?? "Randevu iptal edilemedi.";

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [Authorize(Roles = $"{RoleNames.Admin},{RoleNames.Vet}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(int id, string? returnUrl, CancellationToken ct)
    {
        var actingVetId = await ResolveActingVetIdAsync(ct);
        var (status, error, _) = await appointmentService.ApproveAsync(id, actingVetId, ct);

        if (status == OperationStatus.Forbidden)
            return Forbid();
        if (status == OperationStatus.NotFound)
            return NotFound();

        if (status == OperationStatus.Ok)
            TempData["SuccessMessage"] = "Randevu onaylandı.";
        else
            TempData["ErrorMessage"] = error ?? "Randevu onaylanamadı.";

        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            return Redirect(returnUrl);

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [Authorize(Roles = $"{RoleNames.Admin},{RoleNames.Vet}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(int id, string? reason, string? returnUrl, CancellationToken ct)
    {
        var actingVetId = await ResolveActingVetIdAsync(ct);
        var (status, error, _) = await appointmentService.RejectAsync(id, reason, actingVetId, ct);

        if (status == OperationStatus.Forbidden)
            return Forbid();
        if (status == OperationStatus.NotFound)
            return NotFound();

        if (status == OperationStatus.Ok)
            TempData["SuccessMessage"] = "Randevu reddedildi.";
        else
            TempData["ErrorMessage"] = error ?? "Randevu reddedilemedi.";

        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            return Redirect(returnUrl);

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [Authorize(Roles = $"{RoleNames.Admin},{RoleNames.Vet}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Complete(int id, string examinationNotes, CancellationToken ct)
    {
        var actingVetId = await ResolveActingVetIdAsync(ct);
        var (status, error, _) = await appointmentService.CompleteAsync(id, examinationNotes, actingVetId, ct);

        if (status == OperationStatus.Forbidden)
            return Forbid();
        if (status == OperationStatus.NotFound)
            return NotFound();

        if (status == OperationStatus.Ok)
            TempData["SuccessMessage"] = "Randevu tamamlandı ve muayene notu kaydedildi.";
        else
            TempData["ErrorMessage"] = error ?? "Muayene notu kaydedilemedi.";

        return RedirectToAction(nameof(Details), new { id });
    }

    private async Task<int?> ResolveActingVetIdAsync(CancellationToken ct)
    {
        if (User.IsInRole(RoleNames.Admin))
            return null;

        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(currentUserId))
            return -1;

        return await veterinarianService.GetIdByUserIdAsync(currentUserId, ct) ?? -1;
    }

    private async Task PopulateCreateLookupsAsync(CreateAppointmentViewModel vm, CancellationToken ct)
    {
        var isAdmin = User.IsInRole(RoleNames.Admin);
        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        var pets = await petService.GetAllAsync(
            ownerUserId: isAdmin ? null : currentUserId,
            search: null,
            onlyActive: true,
            ct);

        vm.Pets = pets
            .Select(p => new SelectListItem(
                isAdmin ? $"{p.Name} ({p.Species} - {p.OwnerFullName})" : $"{p.Name} ({p.Species})",
                p.Id.ToString(),
                p.Id == vm.PetId))
            .ToList();

        var clinics = await clinicService.GetAllAsync(onlyActive: true, ct);
        vm.Clinics = clinics
            .Select(c => new SelectListItem(
                $"{c.Name} ({c.OpeningTime} - {c.ClosingTime})",
                c.Id.ToString(),
                c.Id == vm.ClinicId))
            .ToList();
    }
}
