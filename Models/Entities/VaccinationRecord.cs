using System.ComponentModel.DataAnnotations;

namespace VetRandevuSistemi.Models.Entities;

/// <summary>
/// Bir evcil hayvana uygulanan aşı kaydı ve bir sonraki doz tarihi.
/// </summary>
public class VaccinationRecord
{
    public int Id { get; set; }

    [Required]
    public int PetId { get; set; }
    public Pet Pet { get; set; } = null!;

    [Required(ErrorMessage = "Aşı adı zorunludur.")]
    [StringLength(120, MinimumLength = 2, ErrorMessage = "Aşı adı 2 ile 120 karakter arasında olmalıdır.")]
    public string VaccineName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Uygulama tarihi zorunludur.")]
    public DateOnly AdministeredDate { get; set; }

    public DateOnly? NextDueDate { get; set; }

    [StringLength(500, ErrorMessage = "Not en fazla 500 karakter olabilir.")]
    public string? Notes { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
