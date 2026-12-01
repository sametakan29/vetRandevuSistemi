using System.ComponentModel.DataAnnotations;

namespace VetRandevuSistemi.Models.Entities;

/// <summary>
/// Klinikte görev yapan veteriner hekim varlığı.
/// Identity kullanıcısına (Vet rolü) bire-bir bağlıdır.
/// </summary>
public class Veterinarian
{
    public int Id { get; set; }

    [Required]
    public int ClinicId { get; set; }
    public Clinic Clinic { get; set; } = null!;

    [Required]
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser User { get; set; } = null!;

    [Required(ErrorMessage = "Ad Soyad zorunludur.")]
    [StringLength(120, MinimumLength = 3, ErrorMessage = "Ad Soyad 3 ile 120 karakter arasında olmalıdır.")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Uzmanlık alanları zorunludur.")]
    [StringLength(250, MinimumLength = 2, ErrorMessage = "Uzmanlık alanı 2 ile 250 karakter arasında olmalıdır.")]
    public string Specialties { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "Biyografi en fazla 500 karakter olabilir.")]
    public string? Bio { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public ICollection<VeterinarianService> VeterinarianServices { get; set; } = [];
    public ICollection<VetAvailability> Availabilities { get; set; } = [];
}
