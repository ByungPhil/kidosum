using System.Text.Json.Serialization;

namespace KidoDonghaeng.Shared.Models;

public enum PrayerStatus { Praying, Answered, Thanks, Archived }

public enum EntryType { News, Answer, Thanks }

public sealed class JourneyEntry
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public EntryType Type { get; set; }
    public string Text { get; set; } = "";
    public DateTimeOffset At { get; set; }
}

public sealed class Prayer
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Title { get; set; } = "";
    public string Content { get; set; } = "";
    public string Category { get; set; } = Categories.All[0];
    public string Target { get; set; } = "";
    public PrayerStatus Status { get; set; }
    /// <summary>보관하기 직전 상태. 예전 데이터에는 없다.</summary>
    public PrayerStatus? ArchivedFrom { get; set; }
    /// <summary>기도하는 요일. 비어 있으면 매일.</summary>
    public List<DayOfWeek> Days { get; set; } = [];
    public DateTimeOffset CreatedAt { get; set; }
    public List<JourneyEntry> Entries { get; set; } = [];
    public List<DateOnly> PrayedOn { get; set; } = [];
}

public sealed class Reminder
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Title { get; set; } = "";
    public TimeOnly Time { get; set; } = new(6, 30);
    public List<DayOfWeek> Days { get; set; } = [];
    public bool Enabled { get; set; }
}

public sealed class AppData
{
    public const int CurrentVersion = 1;
    public int Version { get; set; }
    public List<Prayer> Prayers { get; set; } = [];
    public List<Reminder> Reminders { get; set; } = [];
    /// <summary>특정 제목에 속하지 않는 기도한 날(자유 기도, 삭제한 제목의 기록).</summary>
    public List<DateOnly> FreeDays { get; set; } = [];
}

public sealed record PrayerDraft(string Title, string Content, string Category, string Target, IReadOnlyList<DayOfWeek> Days);

public static class Categories
{
    public static readonly string[] All = ["가족", "직장", "건강", "나라", "선교"];
}

[JsonSourceGenerationOptions(UseStringEnumConverter = true, WriteIndented = false)]
[JsonSerializable(typeof(AppData))]
public partial class AppJsonContext : JsonSerializerContext;
