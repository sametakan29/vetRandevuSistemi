using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VetRandevuSistemi.Models.Entities;

/// <summary>
/// Hayvan sahibine ait evcil hayvan kaydı.
/// </summary>
public class Pet
{
    public int Id { get; set; }

    [Required]
    public string OwnerId { get; set; } = string.Empty;
    public ApplicationUser Owner { get; set; } = null!;

    [Required(ErrorMessage = "Evcil hayvan adı zorunludur.")]
    [StringLength(80, MinimumLength = 2, ErrorMessage = "Ad 2 ile 80 karakter arasında olmalıdır.")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Tür bilgisi zorunludur.")]
    [StringLength(50, MinimumLength = 2, ErrorMessage = "Tür 2 ile 50 karakter arasında olmalıdır.")]
    public string Species { get; set; } = string.Empty;

    [Required(ErrorMessage = "Irk bilgisi zorunludur.")]
    [StringLength(80, MinimumLength = 2, ErrorMessage = "Irk 2 ile 80 karakter arasında olmalıdır.")]
    public string Breed { get; set; } = string.Empty;

    [Required(ErrorMessage = "Doğum tarihi zorunludur.")]
    public DateOnly BirthDate { get; set; }

    [Column(TypeName = "decimal(6,2)")]
    [Range(typeof(decimal), "0.01", "500", ErrorMessage = "Kilo 0,01 ile 500 kg arasında olmalıdır.")]
    public decimal WeightKg { get; set; }

    [StringLength(300)]
    public string? PhotoPath { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public ICollection<VaccinationRecord> Vaccinations { get; set; } = [];
}
