using System.ComponentModel.DataAnnotations;

namespace VetRandevuSistemi.Models.Entities;

/// <summary>
/// Veteriner hekimin haftalık çalışma / müsaitlik zaman aralığı.
/// </summary>
public class VetAvailability
{
    public int Id { get; set; }

    [Required]
    public int VeterinarianId { get; set; }
    public Veterinarian Veterinarian { get; set; } = null!;

    [Required]
    public DayOfWeek DayOfWeek { get; set; }

    [Required]
    public TimeOnly StartTime { get; set; }

    [Required]
    public TimeOnly EndTime { get; set; }
}
