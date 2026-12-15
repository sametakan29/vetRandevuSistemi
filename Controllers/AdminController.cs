using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetRandevuSistemi.Models.Constants;
using VetRandevuSistemi.Models.Entities;
using VetRandevuSistemi.Models.ViewModels;
using VetRandevuSistemi.Services.Interfaces;

namespace VetRandevuSistemi.Controllers;

[Authorize(Roles = RoleNames.Admin)]
public class AdminController(
    IClinicService clinicService,
    IServiceCatalogService serviceCatalogService,
    IVeterinarianService veterinarianService,
    IPetService petService,
    IVaccinationService vaccinationService,
    IAppointmentService appointmentService) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var allClinics = await clinicService.GetAllAsync(onlyActive: false, ct);
        var activeServices = await serviceCatalogService.GetAllAsync(clinicId: null, onlyActive: true, ct);
        var activeVets = await veterinarianService.GetAllAsync(onlyActive: true, ct: ct);
        var activePets = await petService.GetAllAsync(onlyActive: true, ct: ct);
        var upcomingVaccinations = await vaccinationService.GetAllAsync(onlyUpcoming: true, onlyActive: true, ct: ct);
        var allAppointments = await appointmentService.GetAllAsync(ct: ct);
        var revenueReport = await appointmentService.GetServiceRevenueReportAsync(ct: ct);

        var pending = allAppointments
            .Where(a => a.Status == AppointmentStatus.Pending)
            .OrderBy(a => a.AppointmentDate)
            .ThenBy(a => a.StartTime)
            .ToList();

        var vm = new AdminDashboardViewModel
        {
            TotalClinicCount = allClinics.Count,
            ActiveClinicCount = allClinics.Count(c => c.IsActive),
            ActiveServiceCount = activeServices.Count,
            ActiveVetCount = activeVets.Count,
            ActivePetCount = activePets.Count,
            UpcomingVaccinationCount = upcomingVaccinations.Count,
            PendingAppointmentCount = pending.Count,
            ApprovedAppointmentCount = allAppointments.Count(a => a.Status == AppointmentStatus.Approved),
            CompletedAppointmentCount = allAppointments.Count(a => a.Status == AppointmentStatus.Completed),
            TotalRealizedRevenue = revenueReport.Sum(r => r.RealizedRevenue),
            TotalExpectedRevenue = revenueReport.Sum(r => r.ExpectedRevenue),
            Clinics = allClinics,
            PendingAppointments = pending,
            RevenueReport = revenueReport
        };

        return View(vm);
    }
}
