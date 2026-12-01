using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VetRandevuSistemi.Models.Entities;

/// <summary>
/// Bir kliniğin sunduğu veterinerlik hizmeti (Muayene, Aşı, Kısırlaştırma vb.).
/// </summary>
public class ClinicServiceItem
{
    public int Id { get; set; }

    [Required]
    public int ClinicId { get; set; }
    public Clinic Clinic { get; set; } = null!;

    [Required(ErrorMessage = "Hizmet adı zorunludur.")]
    [StringLength(120, MinimumLength = 2, ErrorMessage = "Hizmet adı 2 ile 120 karakter arasında olmalıdır.")]
    public string Name { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "Açıklama en fazla 500 karakter olabilir.")]
    public string? Description { get; set; }

    [Range(5, 480, ErrorMessage = "Hizmet süresi en az 5, en fazla 480 dakika olmalıdır.")]
    public int DurationMinutes { get; set; } = 30;

    [Column(TypeName = "decimal(18,2)")]
    [Range(0, 1000000, ErrorMessage = "Ücret 0 ile 1.000.000 arasında olmalıdır.")]
    public decimal Price { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public ICollection<VeterinarianService> VeterinarianServices { get; set; } = [];
}
