using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetRandevuSistemi.Models.DTOs;

namespace VetRandevuSistemi.Models.ViewModels;

public class VaccinationListViewModel
{
    public int? SelectedPetId { get; set; }
    public bool OnlyUpcoming { get; set; }
    public IReadOnlyList<SelectListItem> Pets { get; set; } = [];
    public IReadOnlyList<VaccinationRecordDto> Records { get; set; } = [];
}

public class VaccinationFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Evcil hayvan seçimi zorunludur.")]
    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir evcil hayvan seçiniz.")]
    [Display(Name = "Evcil Hayvan")]
    public int PetId { get; set; }

    [Required(ErrorMessage = "Aşı adı zorunludur.")]
    [StringLength(120, MinimumLength = 2, ErrorMessage = "Aşı adı 2 ile 120 karakter arasında olmalıdır.")]
    [Display(Name = "Aşı Adı")]
    public string VaccineName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Uygulama tarihi zorunludur.")]
    [DataType(DataType.Date)]
    [Display(Name = "Yapıldığı Tarih")]
    public DateOnly AdministeredDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);

    [DataType(DataType.Date)]
    [Display(Name = "Bir Sonraki Doz Tarihi (İsteğe Bağlı)")]
    public DateOnly? NextDueDate { get; set; }

    [StringLength(500, ErrorMessage = "Not en fazla 500 karakter olabilir.")]
    [Display(Name = "Notlar")]
    public string? Notes { get; set; }

    [Display(Name = "Aktif")]
    public bool IsActive { get; set; } = true;

    public IReadOnlyList<SelectListItem> Pets { get; set; } = [];
}
