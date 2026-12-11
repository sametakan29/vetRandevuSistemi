using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VetRandevuSistemi.Models.Entities;

/// <summary>
/// Evcil hayvan randevu kaydı. Hizmet süresi ve ücreti randevu anında sabitlenir.
/// </summary>
public class Appointment
{
    public int Id { get; set; }

    [Required]
    public int ClinicId { get; set; }
    public Clinic Clinic { get; set; } = null!;

    [Required]
    public int PetId { get; set; }
    public Pet Pet { get; set; } = null!;

    [Required]
    public int VeterinarianId { get; set; }
    public Veterinarian Veterinarian { get; set; } = null!;

    [Required]
    public int ClinicServiceItemId { get; set; }
    public ClinicServiceItem ClinicServiceItem { get; set; } = null!;

    [Required]
    public DateOnly AppointmentDate { get; set; }

    [Required]
    public TimeOnly StartTime { get; set; }

    [Required]
    public TimeOnly EndTime { get; set; }

    [Range(5, 480)]
    public int DurationMinutes { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    [Range(0, 1000000)]
    public decimal Price { get; set; }

    public AppointmentStatus Status { get; set; } = AppointmentStatus.Pending;

    [StringLength(500)]
    public string? OwnerNotes { get; set; }

    [StringLength(2000)]
    public string? ExaminationNotes { get; set; }

    [StringLength(500)]
    public string? DecisionReason { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAtUtc { get; set; }
}
