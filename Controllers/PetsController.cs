using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetRandevuSistemi.Models.Constants;
using VetRandevuSistemi.Models.DTOs;
using VetRandevuSistemi.Models.ViewModels;
using VetRandevuSistemi.Services.Interfaces;

namespace VetRandevuSistemi.Controllers;

[Authorize]
public class PetsController(
    IPetService petService,
    IVaccinationService vaccinationService,
    IWebHostEnvironment env) : Controller
{
    private static readonly string[] AllowedPhotoExtensions = [".jpg", ".jpeg", ".png", ".webp"];
    private const long MaxPhotoBytes = 2 * 1024 * 1024; // 2 MB

    [HttpGet]
    public async Task<IActionResult> Index(string? search, CancellationToken ct)
    {
        var isAdmin = User.IsInRole(RoleNames.Admin);
        var isVet = User.IsInRole(RoleNames.Vet);
        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        var ownerFilter = (isAdmin || isVet) ? null : currentUserId;
        var onlyActive = !isAdmin;

        var pets = await petService.GetAllAsync(ownerFilter, search, onlyActive, ct);

        return View(new PetListViewModel
        {
            SearchQuery = search,
            Pets = pets
        });
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken ct)
    {
        var isAdmin = User.IsInRole(RoleNames.Admin);
        var isVet = User.IsInRole(RoleNames.Vet);
        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var actingOwner = (isAdmin || isVet) ? null : currentUserId;

        var (status, pet) = await petService.GetByIdAsync(
            id,
            actingOwnerUserId: actingOwner,
            onlyActive: !isAdmin,
            ct);

        if (status == OperationStatus.Forbidden)
            return Forbid();
        if (status == OperationStatus.NotFound || pet is null)
            return NotFound();

        var (_, schedule) = await vaccinationService.GetScheduleForPetAsync(
            id,
            actingOwnerUserId: actingOwner,
            onlyActive: !isAdmin,
            ct);

        return View(new PetDetailsViewModel
        {
            Pet = pet,
            VaccinationSchedule = schedule
        });
    }

    [HttpGet]
    [Authorize(Roles = $"{RoleNames.Member},{RoleNames.Admin}")]
    public IActionResult Create() => View(new PetFormViewModel());

    [HttpPost]
    [Authorize(Roles = $"{RoleNames.Member},{RoleNames.Admin}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(PetFormViewModel model, CancellationToken ct)
    {
        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(currentUserId))
            return Forbid();

        if (model.PhotoFile is not null)
        {
            var photoError = ValidatePhoto(model.PhotoFile);
            if (photoError is not null)
                ModelState.AddModelError(nameof(model.PhotoFile), photoError);
        }

        if (!ModelState.IsValid)
            return View(model);

        string? photoPath = null;
        if (model.PhotoFile is not null)
            photoPath = await SavePhotoAsync(model.PhotoFile, ct);

        var dto = new CreatePetDto(
            model.Name,
            model.Species,
            model.Breed,
            model.BirthDate,
            model.WeightKg,
            photoPath);

        var (success, error, _) = await petService.CreateAsync(currentUserId, dto, ct);
        if (!success)
        {
            DeletePhotoFileIfExists(photoPath);
            ModelState.AddModelError(string.Empty, error ?? "Evcil hayvan eklenemedi.");
            return View(model);
        }

        TempData["SuccessMessage"] = "Evcil hayvan başarıyla kaydedildi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    [Authorize(Roles = $"{RoleNames.Member},{RoleNames.Admin}")]
    public async Task<IActionResult> Edit(int id, CancellationToken ct)
    {
        var isAdmin = User.IsInRole(RoleNames.Admin);
        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        var (status, pet) = await petService.GetByIdAsync(
            id,
            actingOwnerUserId: isAdmin ? null : currentUserId,
            onlyActive: !isAdmin,
            ct);

        if (status == OperationStatus.Forbidden)
            return Forbid();
        if (status == OperationStatus.NotFound || pet is null)
            return NotFound();

        return View(new PetFormViewModel
        {
            Id = pet.Id,
            Name = pet.Name,
            Species = pet.Species,
            Breed = pet.Breed,
            BirthDate = pet.BirthDate,
            WeightKg = pet.WeightKg,
            ExistingPhotoPath = pet.PhotoPath,
            IsActive = pet.IsActive
        });
    }

    [HttpPost]
    [Authorize(Roles = $"{RoleNames.Member},{RoleNames.Admin}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, PetFormViewModel model, CancellationToken ct)
    {
        if (id != model.Id)
            return BadRequest();

        var isAdmin = User.IsInRole(RoleNames.Admin);
        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        var (checkStatus, existingPet) = await petService.GetByIdAsync(
            id,
            actingOwnerUserId: isAdmin ? null : currentUserId,
            onlyActive: !isAdmin,
            ct);

        if (checkStatus == OperationStatus.Forbidden)
            return Forbid();
        if (checkStatus == OperationStatus.NotFound || existingPet is null)
            return NotFound();

        model.ExistingPhotoPath = existingPet.PhotoPath;

        if (model.PhotoFile is not null)
        {
            var photoError = ValidatePhoto(model.PhotoFile);
            if (photoError is not null)
                ModelState.AddModelError(nameof(model.PhotoFile), photoError);
        }

        if (!ModelState.IsValid)
            return View(model);

        var replacePhoto = false;
        string? newPhotoPath = null;

        if (model.PhotoFile is not null)
        {
            newPhotoPath = await SavePhotoAsync(model.PhotoFile, ct);
            replacePhoto = true;
        }
        else if (model.RemovePhoto)
        {
            newPhotoPath = null;
            replacePhoto = true;
        }

        var dto = new UpdatePetDto(
            model.Id,
            model.Name,
            model.Species,
            model.Breed,
            model.BirthDate,
            model.WeightKg,
            newPhotoPath,
            replacePhoto,
            model.IsActive);

        var (status, error, _) = await petService.UpdateAsync(
            dto,
            actingOwnerUserId: isAdmin ? null : currentUserId,
            allowIsActiveChange: isAdmin,
            ct);

        if (status == OperationStatus.Forbidden)
        {
            DeletePhotoFileIfExists(newPhotoPath);
            return Forbid();
        }

        if (status == OperationStatus.NotFound)
        {
            DeletePhotoFileIfExists(newPhotoPath);
            return NotFound();
        }

        if (status == OperationStatus.BadRequest)
        {
            DeletePhotoFileIfExists(newPhotoPath);
            ModelState.AddModelError(string.Empty, error ?? "Evcil hayvan güncellenemedi.");
            return View(model);
        }

        if (replacePhoto && !string.IsNullOrWhiteSpace(existingPet.PhotoPath))
            DeletePhotoFileIfExists(existingPet.PhotoPath);

        TempData["SuccessMessage"] = "Evcil hayvan bilgileri güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Authorize(Roles = $"{RoleNames.Member},{RoleNames.Admin}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var isAdmin = User.IsInRole(RoleNames.Admin);
        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        var (status, error) = await petService.DeleteAsync(
            id,
            actingOwnerUserId: isAdmin ? null : currentUserId,
            ct);

        if (status == OperationStatus.Forbidden)
            return Forbid();
        if (status == OperationStatus.NotFound)
            return NotFound();

        if (status == OperationStatus.Ok)
            TempData["SuccessMessage"] = "Evcil hayvan kaydı pasife alındı.";
        else
            TempData["ErrorMessage"] = error ?? "Evcil hayvan kaydı silinemedi.";

        return RedirectToAction(nameof(Index));
    }

    private static string? ValidatePhoto(IFormFile file)
    {
        if (file.Length == 0)
            return "Yüklenen dosya boş olamaz.";

        if (file.Length > MaxPhotoBytes)
            return "Fotoğraf boyutu en fazla 2 MB olabilir.";

        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AllowedPhotoExtensions.Contains(ext))
            return "Yalnızca JPG, JPEG, PNG veya WEBP formatında fotoğraf yüklenebilir.";

        return null;
    }

    private async Task<string> SavePhotoAsync(IFormFile file, CancellationToken ct)
    {
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        var uploadsDir = Path.Combine(env.WebRootPath, "uploads", "pets");
        Directory.CreateDirectory(uploadsDir);

        var fileName = $"{Guid.NewGuid():N}{ext}";
        var fullPath = Path.Combine(uploadsDir, fileName);

        await using var stream = System.IO.File.Create(fullPath);
        await file.CopyToAsync(stream, ct);

        return $"/uploads/pets/{fileName}";
    }

    private void DeletePhotoFileIfExists(string? relativePath)
    {
        if (string.IsNullOrWhiteSpace(relativePath) || !relativePath.StartsWith("/uploads/pets/", StringComparison.OrdinalIgnoreCase))
            return;

        var trimmed = relativePath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
        var fullPath = Path.Combine(env.WebRootPath, trimmed);
        if (System.IO.File.Exists(fullPath))
            System.IO.File.Delete(fullPath);
    }
}
