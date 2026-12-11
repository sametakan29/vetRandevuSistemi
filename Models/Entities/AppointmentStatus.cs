namespace VetRandevuSistemi.Models.Entities;

public enum AppointmentStatus
{
    Pending = 0,
    Approved = 1,
    Rejected = 2,
    Completed = 3,
    Cancelled = 4
}

public static class AppointmentStatusHelper
{
    public static string ToTurkishName(AppointmentStatus status) => status switch
    {
        AppointmentStatus.Pending => "Bekliyor",
        AppointmentStatus.Approved => "Onaylandı",
        AppointmentStatus.Rejected => "Reddedildi",
        AppointmentStatus.Completed => "Tamamlandı",
        AppointmentStatus.Cancelled => "İptal Edildi",
        _ => status.ToString()
    };

    public static string ToBadgeClass(AppointmentStatus status) => status switch
    {
        AppointmentStatus.Pending => "bg-warning text-dark",
        AppointmentStatus.Approved => "bg-primary",
        AppointmentStatus.Rejected => "bg-danger",
        AppointmentStatus.Completed => "bg-success",
        AppointmentStatus.Cancelled => "bg-secondary",
        _ => "bg-light text-dark"
    };
}
