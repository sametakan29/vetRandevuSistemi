using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetRandevuSistemi.Models.DTOs;
using VetRandevuSistemi.Models.Entities;

namespace VetRandevuSistemi.Models.ViewModels;

public class AppointmentListViewModel
{
    public AppointmentStatus? SelectedStatus { get; set; }
    public IReadOnlyList<SelectListItem> Statuses { get; set; } = [];
    public IReadOnlyList<AppointmentDto> Appointments { get; set; } = [];
}

public class CreateAppointmentViewModel
{
    [Required(ErrorMessage = "Evcil hayvan seçimi zorunludur.")]
    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir evcil hayvan seçiniz.")]
    [Display(Name = "Evcil Hayvan")]
    public int PetId { get; set; }

    [Required(ErrorMessage = "Klinik seçimi zorunludur.")]
    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir klinik seçiniz.")]
    [Display(Name = "Klinik")]
    public int ClinicId { get; set; }

    [Required(ErrorMessage = "Hizmet seçimi zorunludur.")]
    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir hizmet seçiniz.")]
    [Display(Name = "Hizmet")]
    public int ServiceId { get; set; }

    [Required(ErrorMessage = "Veteriner hekim seçimi zorunludur.")]
    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir veteriner hekim seçiniz.")]
    [Display(Name = "Veteriner Hekim")]
    public int VeterinarianId { get; set; }

    [Required(ErrorMessage = "Randevu tarihi zorunludur.")]
    [DataType(DataType.Date)]
    [Display(Name = "Randevu Tarihi")]
    public DateOnly AppointmentDate { get; set; } = DateOnly.FromDateTime(DateTime.Today.AddDays(1));

    [Required(ErrorMessage = "Başlangıç saati zorunludur.")]
    [Display(Name = "Randevu Saati")]
    public TimeOnly StartTime { get; set; } = new(10, 0);

    [StringLength(500, ErrorMessage = "Not en fazla 500 karakter olabilir.")]
    [Display(Name = "Hekime Notunuz (İsteğe Bağlı)")]
    public string? OwnerNotes { get; set; }

    public IReadOnlyList<SelectListItem> Pets { get; set; } = [];
    public IReadOnlyList<SelectListItem> Clinics { get; set; } = [];
}
