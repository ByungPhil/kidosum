using KidoDonghaeng.Shared.Models;

namespace KidoDonghaeng.Shared.Services;

/// <summary>화면과 무관한 핵심 규칙.</summary>
public static class PrayerRules
{
    public static void AddEntry(Prayer prayer, JourneyEntry entry)
    {
        if (prayer.Status == PrayerStatus.Archived)
            throw new InvalidOperationException("보관한 기도제목에는 기록을 남길 수 없습니다.");
        prayer.Entries.Add(entry);
        if (entry.Type == EntryType.Thanks) prayer.Status = PrayerStatus.Thanks;
        else if (entry.Type == EntryType.Answer && prayer.Status == PrayerStatus.Praying) prayer.Status = PrayerStatus.Answered;
    }

    public static void Archive(Prayer prayer)
    {
        if (prayer.Status == PrayerStatus.Archived) return;
        prayer.ArchivedFrom = prayer.Status;
        prayer.Status = PrayerStatus.Archived;
    }

    /// <summary>보관 해제: 보관 전 상태로. 예전 데이터는 남긴 기록에 맞춘다.</summary>
    public static void Restore(Prayer prayer)
    {
        if (prayer.Status != PrayerStatus.Archived) return;
        var before = prayer.ArchivedFrom;
        prayer.ArchivedFrom = null;
        if (before is { } status && status != PrayerStatus.Archived)
        {
            prayer.Status = status;
            return;
        }
        prayer.Status = prayer.Entries.Any(e => e.Type == EntryType.Thanks) ? PrayerStatus.Thanks
            : prayer.Entries.Any(e => e.Type == EntryType.Answer) ? PrayerStatus.Answered
            : PrayerStatus.Praying;
    }

    /// <summary>다시 기도중으로. 기록은 지우지 않는다.</summary>
    public static void Reopen(Prayer prayer) => prayer.Status = PrayerStatus.Praying;

    public static bool IsForDay(Prayer prayer, DayOfWeek day) =>
        prayer.Status == PrayerStatus.Praying && (prayer.Days.Count == 0 || prayer.Days.Contains(day));

    public static List<Prayer> TodayList(IEnumerable<Prayer> prayers, DateOnly today) =>
        prayers.Where(p => IsForDay(p, today.DayOfWeek)).OrderBy(p => p.CreatedAt).ToList();

    public static IEnumerable<Prayer> Filter(IEnumerable<Prayer> prayers, PrayerStatus status, string? category, string? query)
    {
        var q = query?.Trim() ?? "";
        return prayers
            .Where(p => p.Status == status)
            .Where(p => category is null || p.Category == category)
            .Where(p => q.Length == 0
                || p.Title.Contains(q, StringComparison.OrdinalIgnoreCase)
                || p.Content.Contains(q, StringComparison.OrdinalIgnoreCase)
                || p.Target.Contains(q, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(p => p.CreatedAt);
    }

    public static HashSet<DateOnly> PrayedDays(AppData data) =>
        data.Prayers.SelectMany(p => p.PrayedOn).Concat(data.FreeDays).ToHashSet();

    public static int DayNumber(Prayer prayer, DateOnly today) =>
        Math.Max(1, today.DayNumber - DateOnly.FromDateTime(prayer.CreatedAt.LocalDateTime).DayNumber + 1);
}
