namespace VetRandevuSistemi.Models.Entities;

/// <summary>
/// Veteriner hekim ile verebildiği hizmetler arasındaki çoka-çok ilişki tablosu.
/// </summary>
public class VeterinarianService
{
    public int VeterinarianId { get; set; }
    public Veterinarian Veterinarian { get; set; } = null!;

    public int ClinicServiceItemId { get; set; }
    public ClinicServiceItem ClinicServiceItem { get; set; } = null!;
}
