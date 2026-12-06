using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VetRandevuSistemi.Models.Entities;

namespace VetRandevuSistemi.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<Clinic> Clinics => Set<Clinic>();
    public DbSet<ClinicServiceItem> ClinicServices => Set<ClinicServiceItem>();
    public DbSet<Veterinarian> Veterinarians => Set<Veterinarian>();
    public DbSet<VeterinarianService> VeterinarianServices => Set<VeterinarianService>();
    public DbSet<VetAvailability> VetAvailabilities => Set<VetAvailability>();
    public DbSet<Pet> Pets => Set<Pet>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Clinic>(entity =>
        {
            entity.HasIndex(c => c.Name);
        });

        builder.Entity<ClinicServiceItem>(entity =>
        {
            entity.Property(s => s.Price).HasPrecision(18, 2);

            entity.ToTable(t =>
                t.HasCheckConstraint("CK_ClinicServices_DurationMinutes", "\"DurationMinutes\" >= 5"));

            entity.HasOne(s => s.Clinic)
                .WithMany(c => c.Services)
                .HasForeignKey(s => s.ClinicId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(s => new { s.ClinicId, s.Name });
        });

        builder.Entity<Veterinarian>(entity =>
        {
            entity.HasIndex(v => v.UserId).IsUnique();

            entity.HasOne(v => v.Clinic)
                .WithMany(c => c.Veterinarians)
                .HasForeignKey(v => v.ClinicId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(v => v.User)
                .WithMany()
                .HasForeignKey(v => v.UserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<VeterinarianService>(entity =>
        {
            entity.HasKey(vs => new { vs.VeterinarianId, vs.ClinicServiceItemId });

            entity.HasOne(vs => vs.Veterinarian)
                .WithMany(v => v.VeterinarianServices)
                .HasForeignKey(vs => vs.VeterinarianId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(vs => vs.ClinicServiceItem)
                .WithMany(s => s.VeterinarianServices)
                .HasForeignKey(vs => vs.ClinicServiceItemId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<VetAvailability>(entity =>
        {
            entity.HasOne(a => a.Veterinarian)
                .WithMany(v => v.Availabilities)
                .HasForeignKey(a => a.VeterinarianId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(a => new { a.VeterinarianId, a.DayOfWeek, a.StartTime });
        });

        builder.Entity<Pet>(entity =>
        {
            entity.Property(p => p.WeightKg).HasPrecision(6, 2);

            entity.ToTable(t =>
                t.HasCheckConstraint("CK_Pets_WeightKg", "\"WeightKg\" > 0"));

            entity.HasOne(p => p.Owner)
                .WithMany()
                .HasForeignKey(p => p.OwnerId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(p => new { p.OwnerId, p.Name });
        });
    }
}
