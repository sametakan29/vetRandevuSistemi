using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;
using VetRandevuSistemi.Models.DTOs;

namespace VetRandevuSistemi.Models.ViewModels;

public class PetListViewModel
{
    public string? SearchQuery { get; set; }
    public IReadOnlyList<PetDto> Pets { get; set; } = [];
}

public class PetDetailsViewModel
{
    public PetDto Pet { get; set; } = null!;
    public PetVaccinationScheduleDto? VaccinationSchedule { get; set; }
}

public class PetFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Evcil hayvan adı zorunludur.")]
    [StringLength(80, MinimumLength = 2, ErrorMessage = "Ad 2 ile 80 karakter arasında olmalıdır.")]
    [Display(Name = "Hayvan Adı")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Tür bilgisi zorunludur.")]
    [StringLength(50, MinimumLength = 2, ErrorMessage = "Tür 2 ile 50 karakter arasında olmalıdır.")]
    [Display(Name = "Tür")]
    public string Species { get; set; } = string.Empty;

    [Required(ErrorMessage = "Irk bilgisi zorunludur.")]
    [StringLength(80, MinimumLength = 2, ErrorMessage = "Irk 2 ile 80 karakter arasında olmalıdır.")]
    [Display(Name = "Irk")]
    public string Breed { get; set; } = string.Empty;

    [Required(ErrorMessage = "Doğum tarihi zorunludur.")]
    [DataType(DataType.Date)]
    [Display(Name = "Doğum Tarihi")]
    public DateOnly BirthDate { get; set; } = DateOnly.FromDateTime(DateTime.Today.AddYears(-1));

    [Required(ErrorMessage = "Kilo bilgisi zorunludur.")]
    [Range(typeof(decimal), "0.01", "500", ErrorMessage = "Kilo 0,01 ile 500 kg arasında olmalıdır.")]
    [Display(Name = "Kilo (kg)")]
    public decimal WeightKg { get; set; }

    [Display(Name = "Fotoğraf (İsteğe Bağlı)")]
    public IFormFile? PhotoFile { get; set; }

    public string? ExistingPhotoPath { get; set; }

    [Display(Name = "Fotoğrafı Kaldır")]
    public bool RemovePhoto { get; set; }

    [Display(Name = "Aktif")]
    public bool IsActive { get; set; } = true;
}
