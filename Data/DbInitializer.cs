using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetRandevuSistemi.Models.Constants;
using VetRandevuSistemi.Models.Entities;

namespace VetRandevuSistemi.Data;

public static class DbInitializer
{
    public static async Task InitializeAsync(IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var services = scope.ServiceProvider;

        var db = services.GetRequiredService<AppDbContext>();
        await db.Database.MigrateAsync();

        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var role in RoleNames.All)
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));
        }

        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        await EnsureUserAsync(
            userManager,
            email: "b241210060@sakarya.edu.tr",
            password: "sau",
            fullName: "Sistem Yöneticisi",
            role: RoleNames.Admin);

        if (!await db.Clinics.AnyAsync())
        {
            db.Clinics.AddRange(
                new Clinic
                {
                    Name = "PatiVet Merkez Kliniği",
                    Address = "Arabacıalanı Mah. Mehmet Akif Ersoy Cad. No:42, Serdivan / Sakarya",
                    Phone = "0264 555 01 01",
                    OpeningTime = new TimeOnly(9, 0),
                    ClosingTime = new TimeOnly(19, 0),
                    IsActive = true
                },
                new Clinic
                {
                    Name = "Adapazarı Egzotik ve Küçük Hayvan Kliniği",
                    Address = "Semerciler Mah. Atatürk Bulvarı No:18, Adapazarı / Sakarya",
                    Phone = "0264 555 02 02",
                    OpeningTime = new TimeOnly(8, 30),
                    ClosingTime = new TimeOnly(18, 0),
                    IsActive = true
                });

            await db.SaveChangesAsync();
        }
    }

    private static async Task EnsureUserAsync(
        UserManager<ApplicationUser> userManager,
        string email,
        string password,
        string fullName,
        string role)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
        {
            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                FullName = fullName,
                EmailConfirmed = true
            };

            var createResult = await userManager.CreateAsync(user, password);
            if (!createResult.Succeeded)
            {
                var errors = string.Join("; ", createResult.Errors.Select(e => e.Description));
                throw new InvalidOperationException($"Seed kullanıcısı oluşturulamadı ({email}): {errors}");
            }
        }

        if (!await userManager.IsInRoleAsync(user, role))
            await userManager.AddToRoleAsync(user, role);
    }
}
