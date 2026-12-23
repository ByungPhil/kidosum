using KidoDonghaeng.Shared.Models;

namespace KidoDonghaeng.Shared.Services;

public sealed record PlannedAlarm(int Id, string Title, DayOfWeek Day, TimeOnly Time)
{
    /// <summary>예약 내용이 바뀌었는지 비교하는 값.</summary>
    public string Signature => $"{Title}|{Time.Hour:00}:{Time.Minute:00}|{(int)Day}";

    public DateTime NextAfter(DateTime now)
    {
        var next = now.Date.AddDays(((int)Day - (int)now.DayOfWeek + 7) % 7) + Time.ToTimeSpan();
        return next <= now ? next.AddDays(7) : next;
    }
}

public sealed record PendingAlarm(int Id, string? Signature, DateTime? NotifyTime);

public static class ReminderPlan
{
    /// <summary>늦게 울리는 알림을 다음 주로 미루지 않기 위한 여유.</summary>
    private static readonly TimeSpan Grace = TimeSpan.FromHours(1);

    /// <summary>알림과 요일이 같으면 항상 같은 번호.</summary>
    public static List<PlannedAlarm> Build(IEnumerable<Reminder> reminders) =>
        reminders.Where(r => r.Enabled)
            .SelectMany(r => r.Days.Select(day => new PlannedAlarm(
                (int)(BitConverter.ToUInt32(r.Id.ToByteArray(), 0) % 200_000_000) * 8 + (int)day, r.Title, day, r.Time)))
            .ToList();

    public static (List<PlannedAlarm> Schedule, List<int> Cancel) Diff(
        IReadOnlyList<PlannedAlarm> wanted, IReadOnlyList<PendingAlarm> pending, DateTime now)
    {
        var schedule = wanted.Where(w => !pending.Any(p =>
            p.Id == w.Id && p.Signature == w.Signature && !(p.NotifyTime < now - Grace))).ToList();
        var cancel = pending.Where(p => wanted.All(w => w.Id != p.Id)).Select(p => p.Id).ToList();
        return (schedule, cancel);
    }
}
