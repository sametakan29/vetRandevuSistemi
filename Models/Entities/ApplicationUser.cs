using Microsoft.AspNetCore.Identity;

namespace VetRandevuSistemi.Models.Entities;

/// <summary>
/// Sistem kullanıcısı (Admin, Veteriner veya Hayvan Sahibi).
/// </summary>
public class ApplicationUser : IdentityUser
{
    public string FullName { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
