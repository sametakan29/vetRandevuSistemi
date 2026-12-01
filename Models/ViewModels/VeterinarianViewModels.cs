using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetRandevuSistemi.Models.DTOs;

namespace VetRandevuSistemi.Models.ViewModels;

public class VeterinarianListViewModel
{
    public int? SelectedClinicId { get; set; }
    public string? SpecialtyQuery { get; set; }
    public IReadOnlyList<SelectListItem> Clinics { get; set; } = [];
    public IReadOnlyList<VeterinarianDto> Veterinarians { get; set; } = [];
    public int? CurrentVetId { get; set; }
}

public class CreateVeterinarianViewModel
{
    [Required(ErrorMessage = "Klinik seçimi zorunludur.")]
    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir klinik seçiniz.")]
    [Display(Name = "Klinik")]
    public int ClinicId { get; set; }

    [Required(ErrorMessage = "Ad Soyad zorunludur.")]
    [StringLength(120, MinimumLength = 3, ErrorMessage = "Ad Soyad 3 ile 120 karakter arasında olmalıdır.")]
    [Display(Name = "Ad Soyad")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "E-posta adresi zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
    [Display(Name = "E-posta (Giriş Hesabı)")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Şifre zorunludur.")]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "Şifre en az 3 karakter olmalıdır.")]
    [DataType(DataType.Password)]
    [Display(Name = "Şifre")]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "Şifre tekrarı zorunludur.")]
    [DataType(DataType.Password)]
    [Compare(nameof(Password), ErrorMessage = "Şifreler eşleşmiyor.")]
    [Display(Name = "Şifre Tekrar")]
    public string ConfirmPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "Uzmanlık alanları zorunludur.")]
    [StringLength(250, MinimumLength = 2, ErrorMessage = "Uzmanlık alanları 2 ile 250 karakter arasında olmalıdır.")]
    [Display(Name = "Uzmanlık Alanları")]
    public string Specialties { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "Biyografi en fazla 500 karakter olabilir.")]
    [Display(Name = "Biyografi / Notlar")]
    public string? Bio { get; set; }

    [Display(Name = "Verebildiği Hizmetler")]
    public List<int> SelectedServiceIds { get; set; } = [];

    public IReadOnlyList<SelectListItem> Clinics { get; set; } = [];
}

public class EditVeterinarianViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Klinik seçimi zorunludur.")]
    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir klinik seçiniz.")]
    [Display(Name = "Klinik")]
    public int ClinicId { get; set; }

    [Display(Name = "E-posta")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Ad Soyad zorunludur.")]
    [StringLength(120, MinimumLength = 3, ErrorMessage = "Ad Soyad 3 ile 120 karakter arasında olmalıdır.")]
    [Display(Name = "Ad Soyad")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Uzmanlık alanları zorunludur.")]
    [StringLength(250, MinimumLength = 2, ErrorMessage = "Uzmanlık alanları 2 ile 250 karakter arasında olmalıdır.")]
    [Display(Name = "Uzmanlık Alanları")]
    public string Specialties { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "Biyografi en fazla 500 karakter olabilir.")]
    [Display(Name = "Biyografi / Notlar")]
    public string? Bio { get; set; }

    [Display(Name = "Aktif")]
    public bool IsActive { get; set; } = true;

    [Display(Name = "Verebildiği Hizmetler")]
    public List<int> SelectedServiceIds { get; set; } = [];

    public IReadOnlyList<SelectListItem> Clinics { get; set; } = [];
}

public class VetAvailabilityPageViewModel
{
    public VeterinarianDto Veterinarian { get; set; } = null!;
    public AddAvailabilityFormViewModel Form { get; set; } = new();
    public IReadOnlyList<SelectListItem> Days { get; set; } = [];
}

public class AddAvailabilityFormViewModel
{
    public int VeterinarianId { get; set; }

    [Required(ErrorMessage = "Gün seçimi zorunludur.")]
    [Display(Name = "Gün")]
    public DayOfWeek DayOfWeek { get; set; } = DayOfWeek.Monday;

    [Required(ErrorMessage = "Başlangıç saati zorunludur.")]
    [Display(Name = "Başlangıç Saati")]
    public TimeOnly StartTime { get; set; } = new(9, 0);

    [Required(ErrorMessage = "Bitiş saati zorunludur.")]
    [Display(Name = "Bitiş Saati")]
    public TimeOnly EndTime { get; set; } = new(17, 0);
}
