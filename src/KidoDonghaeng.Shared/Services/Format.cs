using KidoDonghaeng.Shared.Models;

namespace KidoDonghaeng.Shared.Services;

/// <summary>기기 언어 설정과 무관한 한국어 표기.</summary>
public static class Format
{
    private static readonly string[] Week = ["일", "월", "화", "수", "목", "금", "토"];

    public static string Day(DayOfWeek day) => Week[(int)day];
    public static string Date(DateOnly d) => $"{d.Month}월 {d.Day}일";
    public static string Date(DateTimeOffset d) => Date(DateOnly.FromDateTime(d.LocalDateTime));
    public static string DateWithWeek(DateOnly d) => $"{Date(d)} {Day(d.DayOfWeek)}요일";

    public static string Days(IReadOnlyCollection<DayOfWeek> days)
    {
        if (days.Count is 0 or 7) return "매일";
        return string.Join("·", days.Order().Select(Day));
    }

    public static string Status(PrayerStatus s) => s switch
    {
        PrayerStatus.Praying => "기도중",
        PrayerStatus.Answered => "응답",
        PrayerStatus.Thanks => "감사",
        _ => "보관"
    };

    public static string Entry(EntryType t) => t switch
    {
        EntryType.News => "중간 소식",
        EntryType.Answer => "응답",
        _ => "감사"
    };
}
