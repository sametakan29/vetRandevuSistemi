namespace VetRandevuSistemi.Models.Constants;

/// <summary>
/// Haftanın günlerini Pazartesi'den başlatarak Türkçe adlandırır ve sıralar.
/// </summary>
public static class DayOfWeekHelper
{
    public static readonly DayOfWeek[] OrderedDays =
    [
        DayOfWeek.Monday,
        DayOfWeek.Tuesday,
        DayOfWeek.Wednesday,
        DayOfWeek.Thursday,
        DayOfWeek.Friday,
        DayOfWeek.Saturday,
        DayOfWeek.Sunday
    ];

    public static int GetSortOrder(DayOfWeek day) =>
        day == DayOfWeek.Sunday ? 7 : (int)day;

    public static string ToTurkishName(DayOfWeek day) => day switch
    {
        DayOfWeek.Monday => "Pazartesi",
        DayOfWeek.Tuesday => "Salı",
        DayOfWeek.Wednesday => "Çarşamba",
        DayOfWeek.Thursday => "Perşembe",
        DayOfWeek.Friday => "Cuma",
        DayOfWeek.Saturday => "Cumartesi",
        DayOfWeek.Sunday => "Pazar",
        _ => day.ToString()
    };
}
