using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetRandevuSistemi.Mcp;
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
            {
                var roleResult = await roleManager.CreateAsync(new IdentityRole(role));
                if (!roleResult.Succeeded)
                {
                    var errors = string.Join("; ", roleResult.Errors.Select(e => e.Description));
                    throw new InvalidOperationException($"Seed rolü oluşturulamadı ({role}): {errors}");
                }
            }
        }

        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var adminUser = await EnsureUserAsync(
            userManager,
            email: "b241210060@sakarya.edu.tr",
            password: "sau",
            fullName: "Sistem Yöneticisi",
            role: RoleNames.Admin);
        await EnsureMcpTokenAsync(userManager, adminUser, "pativet-admin-mcp-token-2026");

        var merkezClinic = await EnsureClinicAsync(
            db,
            name: "PatiVet Merkez Kliniği",
            address: "Arabacıalanı Mah. Mehmet Akif Ersoy Cad. No:42, Serdivan / Sakarya",
            phone: "0264 555 01 01",
            openingTime: new TimeOnly(9, 0),
            closingTime: new TimeOnly(19, 0));

        var adapazariClinic = await EnsureClinicAsync(
            db,
            name: "Adapazarı Egzotik ve Küçük Hayvan Kliniği",
            address: "Semerciler Mah. Atatürk Bulvarı No:18, Adapazarı / Sakarya",
            phone: "0264 555 02 02",
            openingTime: new TimeOnly(8, 30),
            closingTime: new TimeOnly(18, 0));

        var mMuayene = await EnsureServiceAsync(db, merkezClinic.Id, "Genel Muayene", "Kapsamlı fiziksel kontrol ve sağlık değerlendirmesi.", 30, 600m);
        var mAsi = await EnsureServiceAsync(db, merkezClinic.Id, "Aşı Uygulaması", "Karma, kuduz ve iç-dış parazit aşı uygulamaları.", 20, 450m);
        var mKisirlastirma = await EnsureServiceAsync(db, merkezClinic.Id, "Kısırlaştırma Operasyonu", "Steril ameliyathane ortamında cerrahi kısırlaştırma.", 60, 3500m);
        var mDis = await EnsureServiceAsync(db, merkezClinic.Id, "Diş Temizliği", "Ultrasonik diş taşı temizliği ve ağız sağlığı bakımı.", 45, 1800m);
        var mTiras = await EnsureServiceAsync(db, merkezClinic.Id, "Tıraş ve Bakım", "Hijyenik tüy kesimi, banyo ve tırnak bakımı.", 45, 900m);

        var aMuayene = await EnsureServiceAsync(db, adapazariClinic.Id, "Egzotik Hayvan Muayenesi", "Kuş, tavşan, hamster ve sürüngen genel muayenesi.", 30, 750m);
        var aAsi = await EnsureServiceAsync(db, adapazariClinic.Id, "Aşı ve Koruyucu Hekimlik", "Tür bazlı rutin aşılama ve koruyucu bakım.", 20, 500m);
        var aDerm = await EnsureServiceAsync(db, adapazariClinic.Id, "Dermatoloji Muayenesi", "Deri, tüy ve alerji kaynaklı rahatsızlıkların tanı ve tedavisi.", 30, 850m);

        var vet1 = await EnsureVeterinarianAsync(
            db,
            userManager,
            email: "vet1@pativet.com",
            password: "sau",
            fullName: "Vet. Hek. Ayşe Demir",
            clinicId: merkezClinic.Id,
            specialties: "Küçük Hayvan, Cerrahi",
            bio: "Küçük hayvan cerrahisi ve ortopedi alanında 10 yıllık deneyim.",
            serviceIds: [mMuayene.Id, mAsi.Id, mKisirlastirma.Id, mDis.Id],
            defaultDays: [DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday],
            startTime: new TimeOnly(9, 0),
            endTime: new TimeOnly(17, 0));

        var vet2 = await EnsureVeterinarianAsync(
            db,
            userManager,
            email: "vet2@pativet.com",
            password: "sau",
            fullName: "Vet. Hek. Mehmet Kaya",
            clinicId: merkezClinic.Id,
            specialties: "Küçük Hayvan, Dermatoloji",
            bio: "Aşı takibi, koruyucu hekimlik ve dermatoloji uzmanı.",
            serviceIds: [mMuayene.Id, mAsi.Id, mTiras.Id],
            defaultDays: [DayOfWeek.Monday, DayOfWeek.Wednesday, DayOfWeek.Friday, DayOfWeek.Saturday],
            startTime: new TimeOnly(10, 0),
            endTime: new TimeOnly(18, 30));

        var vet3 = await EnsureVeterinarianAsync(
            db,
            userManager,
            email: "vet3@pativet.com",
            password: "sau",
            fullName: "Vet. Hek. Zeynep Aydın",
            clinicId: adapazariClinic.Id,
            specialties: "Egzotik Hayvan, Dermatoloji",
            bio: "Egzotik canlılar ve küçük memeliler üzerine uzman hekim.",
            serviceIds: [aMuayene.Id, aAsi.Id, aDerm.Id],
            defaultDays: [DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Thursday, DayOfWeek.Friday],
            startTime: new TimeOnly(9, 0),
            endTime: new TimeOnly(17, 30));

        var uye1 = await EnsureUserAsync(userManager, "uye1@pativet.com", "sau", "Ahmet Yılmaz", RoleNames.Member);
        var uye2 = await EnsureUserAsync(userManager, "uye2@pativet.com", "sau", "Elif Kaya", RoleNames.Member);

        await EnsureMcpTokenAsync(userManager, uye1, "pativet-uye1-mcp-token-2026");
        await EnsureMcpTokenAsync(userManager, uye2, "pativet-uye2-mcp-token-2026");

        var pamuk = await EnsurePetAsync(db, uye1.Id, "Pamuk", "Kedi", "Van Kedisi", new DateOnly(2023, 5, 14), 4.20m);
        var karabas = await EnsurePetAsync(db, uye1.Id, "Karabaş", "Köpek", "Golden Retriever", new DateOnly(2021, 9, 3), 28.50m);
        var boncuk = await EnsurePetAsync(db, uye2.Id, "Boncuk", "Kuş", "Muhabbet Kuşu", new DateOnly(2024, 3, 20), 0.04m);

        await EnsureVaccinationAsync(db, pamuk.Id, "Karma Aşı (FVRCP)", new DateOnly(2026, 2, 15), new DateOnly(2027, 2, 15), "Yıllık tekrar dozu sorunsuz uygulandı.");
        await EnsureVaccinationAsync(db, pamuk.Id, "Kuduz Aşısı", new DateOnly(2026, 5, 10), new DateOnly(2027, 5, 10), "Yan etki gözlenmedi.");
        await EnsureVaccinationAsync(db, pamuk.Id, "İç-Dış Parazit", new DateOnly(2026, 10, 1), new DateOnly(2027, 1, 1), "3 aylık rutin uygulama.");
        await EnsureVaccinationAsync(db, karabas.Id, "Kuduz Aşısı", new DateOnly(2026, 3, 20), new DateOnly(2027, 3, 20), "Yıllık zorunlu doz.");
        await EnsureVaccinationAsync(db, karabas.Id, "Karma Aşı (DHPPi)", new DateOnly(2026, 8, 12), new DateOnly(2027, 8, 12), "Genel durumu iyi.");
        await EnsureVaccinationAsync(db, boncuk.Id, "Genel Parazit Koruma", new DateOnly(2026, 9, 5), new DateOnly(2027, 3, 5), "Kafes hijyeni önerildi.");

        await EnsureAppointmentAsync(
            db,
            clinicId: merkezClinic.Id,
            petId: pamuk.Id,
            veterinarianId: vet1.Id,
            service: mMuayene,
            date: new DateOnly(2026, 12, 7),
            startTime: new TimeOnly(10, 0),
            status: AppointmentStatus.Completed,
            ownerNotes: "Yıllık rutin kontrol randevusu.",
            examinationNotes: "Genel sağlık durumu çok iyi, ateş ve nabız normal. Yıllık parazit takibi önerildi.");

        await EnsureAppointmentAsync(
            db,
            clinicId: merkezClinic.Id,
            petId: karabas.Id,
            veterinarianId: vet2.Id,
            service: mAsi,
            date: new DateOnly(2026, 12, 16),
            startTime: new TimeOnly(11, 0),
            status: AppointmentStatus.Approved,
            ownerNotes: "Rutin aşı takibi için geliyoruz.",
            examinationNotes: null);

        await EnsureAppointmentAsync(
            db,
            clinicId: adapazariClinic.Id,
            petId: boncuk.Id,
            veterinarianId: vet3.Id,
            service: aMuayene,
            date: new DateOnly(2026, 12, 17),
            startTime: new TimeOnly(14, 0),
            status: AppointmentStatus.Pending,
            ownerNotes: "Tüy dökülmesi kontrolü.",
            examinationNotes: null);
    }

    private static async Task<ApplicationUser> EnsureUserAsync(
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
        {
            var roleResult = await userManager.AddToRoleAsync(user, role);
            if (!roleResult.Succeeded)
            {
                var errors = string.Join("; ", roleResult.Errors.Select(e => e.Description));
                throw new InvalidOperationException($"Seed kullanıcısına rol atanamadı ({email} -> {role}): {errors}");
            }
        }

        return user;
    }

    private static async Task EnsureMcpTokenAsync(
        UserManager<ApplicationUser> userManager,
        ApplicationUser user,
        string defaultToken)
    {
        var existing = await userManager.GetAuthenticationTokenAsync(
            user,
            McpApiKeyAuthenticationHandler.TokenLoginProvider,
            McpApiKeyAuthenticationHandler.TokenName);

        if (!string.IsNullOrWhiteSpace(existing))
            return;

        var result = await userManager.SetAuthenticationTokenAsync(
            user,
            McpApiKeyAuthenticationHandler.TokenLoginProvider,
            McpApiKeyAuthenticationHandler.TokenName,
            defaultToken);

        if (!result.Succeeded)
        {
            var errors = string.Join("; ", result.Errors.Select(e => e.Description));
            throw new InvalidOperationException($"Seed MCP tokenı oluşturulamadı ({user.Email}): {errors}");
        }
    }

    private static async Task<Clinic> EnsureClinicAsync(
        AppDbContext db,
        string name,
        string address,
        string phone,
        TimeOnly openingTime,
        TimeOnly closingTime)
    {
        var existing = await db.Clinics.FirstOrDefaultAsync(c => c.Name == name);
        if (existing is not null)
            return existing;

        var clinic = new Clinic
        {
            Name = name,
            Address = address,
            Phone = phone,
            OpeningTime = openingTime,
            ClosingTime = closingTime,
            IsActive = true
        };

        db.Clinics.Add(clinic);
        await db.SaveChangesAsync();
        return clinic;
    }

    private static async Task<ClinicServiceItem> EnsureServiceAsync(
        AppDbContext db,
        int clinicId,
        string name,
        string description,
        int durationMinutes,
        decimal price)
    {
        var existing = await db.ClinicServices.FirstOrDefaultAsync(s => s.ClinicId == clinicId && s.Name == name);
        if (existing is not null)
            return existing;

        var service = new ClinicServiceItem
        {
            ClinicId = clinicId,
            Name = name,
            Description = description,
            DurationMinutes = durationMinutes,
            Price = price,
            IsActive = true
        };

        db.ClinicServices.Add(service);
        await db.SaveChangesAsync();
        return service;
    }

    private static async Task<Veterinarian> EnsureVeterinarianAsync(
        AppDbContext db,
        UserManager<ApplicationUser> userManager,
        string email,
        string password,
        string fullName,
        int clinicId,
        string specialties,
        string bio,
        int[] serviceIds,
        DayOfWeek[] defaultDays,
        TimeOnly startTime,
        TimeOnly endTime)
    {
        var user = await EnsureUserAsync(userManager, email, password, fullName, RoleNames.Vet);

        var vet = await db.Veterinarians
            .Include(v => v.VeterinarianServices)
            .Include(v => v.Availabilities)
            .FirstOrDefaultAsync(v => v.UserId == user.Id);

        if (vet is null)
        {
            vet = new Veterinarian
            {
                ClinicId = clinicId,
                UserId = user.Id,
                FullName = fullName,
                Specialties = specialties,
                Bio = bio,
                IsActive = true
            };

            foreach (var serviceId in serviceIds.Distinct())
            {
                vet.VeterinarianServices.Add(new VeterinarianService
                {
                    ClinicServiceItemId = serviceId
                });
            }

            foreach (var day in defaultDays.Distinct())
            {
                vet.Availabilities.Add(new VetAvailability
                {
                    DayOfWeek = day,
                    StartTime = startTime,
                    EndTime = endTime
                });
            }

            db.Veterinarians.Add(vet);
            await db.SaveChangesAsync();
        }

        return vet;
    }

    private static async Task<Pet> EnsurePetAsync(
        AppDbContext db,
        string ownerId,
        string name,
        string species,
        string breed,
        DateOnly birthDate,
        decimal weightKg)
    {
        var existing = await db.Pets.FirstOrDefaultAsync(p => p.OwnerId == ownerId && p.Name == name);
        if (existing is not null)
            return existing;

        var pet = new Pet
        {
            OwnerId = ownerId,
            Name = name,
            Species = species,
            Breed = breed,
            BirthDate = birthDate,
            WeightKg = weightKg,
            IsActive = true
        };
        db.Pets.Add(pet);
        await db.SaveChangesAsync();
        return pet;
    }

    private static async Task EnsureVaccinationAsync(
        AppDbContext db,
        int petId,
        string vaccineName,
        DateOnly administeredDate,
        DateOnly? nextDueDate,
        string? notes)
    {
        var exists = await db.VaccinationRecords.AnyAsync(v =>
            v.PetId == petId &&
            v.VaccineName == vaccineName &&
            v.AdministeredDate == administeredDate);

        if (exists)
            return;

        db.VaccinationRecords.Add(new VaccinationRecord
        {
            PetId = petId,
            VaccineName = vaccineName,
            AdministeredDate = administeredDate,
            NextDueDate = nextDueDate,
            Notes = notes,
            IsActive = true
        });
        await db.SaveChangesAsync();
    }

    private static async Task EnsureAppointmentAsync(
        AppDbContext db,
        int clinicId,
        int petId,
        int veterinarianId,
        ClinicServiceItem service,
        DateOnly date,
        TimeOnly startTime,
        AppointmentStatus status,
        string? ownerNotes,
        string? examinationNotes)
    {
        var exists = await db.Appointments.AnyAsync(a =>
            a.PetId == petId &&
            a.VeterinarianId == veterinarianId &&
            a.AppointmentDate == date &&
            a.StartTime == startTime);

        if (exists)
            return;

        db.Appointments.Add(new Appointment
        {
            ClinicId = clinicId,
            PetId = petId,
            VeterinarianId = veterinarianId,
            ClinicServiceItemId = service.Id,
            AppointmentDate = date,
            StartTime = startTime,
            EndTime = startTime.AddMinutes(service.DurationMinutes),
            DurationMinutes = service.DurationMinutes,
            Price = service.Price,
            Status = status,
            OwnerNotes = ownerNotes,
            ExaminationNotes = examinationNotes
        });
        await db.SaveChangesAsync();
    }
}
