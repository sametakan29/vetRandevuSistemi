using VetRandevuSistemi.Models.DTOs;

namespace VetRandevuSistemi.Models.ViewModels;

public class AdminDashboardViewModel
{
    public int ActiveClinicCount { get; set; }
    public int TotalClinicCount { get; set; }
    public int ActiveServiceCount { get; set; }
    public int ActiveVetCount { get; set; }
    public int ActivePetCount { get; set; }
    public int UpcomingVaccinationCount { get; set; }
    public int PendingAppointmentCount { get; set; }
    public int ApprovedAppointmentCount { get; set; }
    public int CompletedAppointmentCount { get; set; }
    public decimal TotalRealizedRevenue { get; set; }
    public decimal TotalExpectedRevenue { get; set; }

    public IReadOnlyList<ClinicDto> Clinics { get; set; } = [];
    public IReadOnlyList<AppointmentDto> PendingAppointments { get; set; } = [];
    public IReadOnlyList<ServiceRevenueReportItemDto> RevenueReport { get; set; } = [];
}
