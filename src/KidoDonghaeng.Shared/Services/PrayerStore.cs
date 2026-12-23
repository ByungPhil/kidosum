using System.Text.Json;
using KidoDonghaeng.Shared.Models;

namespace KidoDonghaeng.Shared.Services;

/// <summary>
/// 앱 데이터의 단일 창구. 변경은 복사본에 적용해 저장에 성공했을 때만 반영한다.
/// </summary>
public sealed class PrayerStore(IDataStorage storage, TimeProvider clock)
{
    private readonly SemaphoreSlim _gate = new(1, 1);
    private bool _loaded;

    public AppData Data { get; private set; } = NewData();
    public string? LoadWarning { get; private set; }
    /// <summary>원본을 지킬 수 없을 때는 저장을 막는다.</summary>
    public bool IsReadOnly { get; private set; }

    public DateOnly Today => DateOnly.FromDateTime(clock.GetLocalNow().DateTime);

    public Prayer? Find(Guid id) => Data.Prayers.FirstOrDefault(p => p.Id == id);

    public void DismissWarning() => LoadWarning = null;

    private static AppData NewData() => new() { Version = AppData.CurrentVersion };

    public async Task InitializeAsync()
    {
        await _gate.WaitAsync();
        try
        {
            if (_loaded) return;
            await LoadAsync();
            _loaded = true;
        }
        finally { _gate.Release(); }
    }

    private async Task LoadAsync()
    {
        try
        {
            var main = await storage.ReadAsync();
            if (main is not null && TryParse(main, out var data))
            {
                if (data.Version > AppData.CurrentVersion)
                {
                    IsReadOnly = true;
                    LoadWarning = "더 새로운 버전에서 저장한 기록입니다. 기록을 지키기 위해 저장을 막았습니다.";
                    return;
                }
                Data = data;
                return;
            }

            if (main is not null) await storage.PreserveCorruptAsync(main);

            var backup = await storage.ReadBackupAsync();
            if (backup is not null && TryParse(backup, out var restored) && restored.Version <= AppData.CurrentVersion)
            {
                Data = restored;
                LoadWarning = "저장 파일을 읽지 못해 직전 저장본으로 복구했습니다. 마지막 변경은 빠졌을 수 있습니다.";
                await storage.WriteAsync(Serialize(restored), updateBackup: false);
            }
            else if (main is not null || backup is not null)
            {
                if (backup is not null) await storage.PreserveCorruptAsync(backup);
                LoadWarning = "저장 파일이 손상되어 새로 시작합니다. 손상된 원본은 따로 보관해 두었습니다.";
                await storage.WriteAsync(Serialize(Data), updateBackup: false);
            }
        }
        catch (Exception)
        {
            IsReadOnly = true;
            LoadWarning = "저장된 기록을 안전하게 불러오지 못했습니다. 원본을 지키기 위해 저장을 막았습니다. 앱을 다시 열어 주세요.";
        }
    }

    /// <summary>다른 창의 변경을 화면에 반영한다. 읽을 수 없으면 지금 내용을 유지한다.</summary>
    public async Task ReloadAsync()
    {
        await _gate.WaitAsync();
        try
        {
            if (!_loaded || IsReadOnly) return;
            var stored = await storage.ReadAsync();
            if (stored is not null && TryParse(stored, out var latest) && latest.Version <= AppData.CurrentVersion)
                Data = latest;
        }
        finally { _gate.Release(); }
    }

    private static bool TryParse(string json, out AppData data)
    {
        data = null!;
        try
        {
            var parsed = JsonSerializer.Deserialize(json, AppJsonContext.Default.AppData);
            if (parsed is null || parsed.Version < 1 || parsed.Prayers is null || parsed.Reminders is null || parsed.FreeDays is null)
                return false;
            if (parsed.Prayers.Any(p => p is null || p.Title is null || p.Content is null || p.Target is null || p.Category is null
                    || p.Days is null || p.Entries is null || p.PrayedOn is null || p.Entries.Any(e => e is null || e.Text is null)))
                return false;
            if (parsed.Reminders.Any(r => r is null || r.Title is null || r.Days is null))
                return false;
            data = parsed;
            return true;
        }
        catch (JsonException) { return false; }
    }

    private static string Serialize(AppData data) => JsonSerializer.Serialize(data, AppJsonContext.Default.AppData);

    private async Task MutateAsync(Action<AppData> change)
    {
        await InitializeAsync();
        await _gate.WaitAsync();
        try
        {
            if (IsReadOnly) throw new InvalidOperationException("지금은 저장할 수 없습니다.");
            // 다른 창에서 저장한 내용을 덮어쓰지 않도록 저장본을 다시 읽어 적용한다.
            var updateBackup = true;
            var stored = await storage.ReadAsync();
            AppData copy;
            if (stored is not null && TryParse(stored, out var latest))
            {
                if (latest.Version > AppData.CurrentVersion)
                    throw new InvalidOperationException("더 새로운 버전의 기록이 있어 저장할 수 없습니다.");
                copy = latest;
            }
            else
            {
                if (stored is not null)
                {
                    await storage.PreserveCorruptAsync(stored);
                    updateBackup = false;
                }
                copy = JsonSerializer.Deserialize(Serialize(Data), AppJsonContext.Default.AppData)!;
            }
            change(copy);
            await storage.WriteAsync(Serialize(copy), updateBackup);
            Data = copy;
        }
        finally { _gate.Release(); }
    }

    private static Prayer Get(AppData data, Guid id) =>
        data.Prayers.FirstOrDefault(p => p.Id == id) ?? throw new InvalidOperationException("기도제목을 찾을 수 없습니다.");

    private static void Apply(Prayer prayer, PrayerDraft draft)
    {
        var title = draft.Title.Trim();
        if (title.Length == 0) throw new ArgumentException("제목을 입력해 주세요.");
        prayer.Title = title;
        prayer.Content = draft.Content.Trim();
        prayer.Category = draft.Category;
        prayer.Target = draft.Target.Trim();
        prayer.Days = draft.Days.Distinct().Order().ToList();
    }

    public async Task<Guid> AddPrayerAsync(PrayerDraft draft)
    {
        var prayer = new Prayer { CreatedAt = clock.GetLocalNow() };
        Apply(prayer, draft);
        await MutateAsync(d => d.Prayers.Add(prayer));
        return prayer.Id;
    }

    public Task UpdatePrayerAsync(Guid id, PrayerDraft draft) => MutateAsync(d => Apply(Get(d, id), draft));

    public Task DeletePrayerAsync(Guid id) => MutateAsync(d =>
    {
        var prayer = Get(d, id);
        d.FreeDays = d.FreeDays.Union(prayer.PrayedOn).ToList();
        d.Prayers.Remove(prayer);
    });

    public Task AddEntryAsync(Guid id, EntryType type, string text) => MutateAsync(d =>
        PrayerRules.AddEntry(Get(d, id), new JourneyEntry { Type = type, Text = text.Trim(), At = clock.GetLocalNow() }));

    public Task ArchiveAsync(Guid id) => MutateAsync(d => PrayerRules.Archive(Get(d, id)));

    public Task RestoreAsync(Guid id) => MutateAsync(d => PrayerRules.Restore(Get(d, id)));

    public Task ReopenAsync(Guid id) => MutateAsync(d => PrayerRules.Reopen(Get(d, id)));

    /// <summary>화면에 보인 날짜가 지났으면 기록하지 않고 false를 돌려준다.</summary>
    public async Task<bool> SetPrayedAsync(Guid id, bool prayed, DateOnly shownDate)
    {
        if (shownDate != Today) return false;
        await MutateAsync(d =>
        {
            var prayer = Get(d, id);
            prayer.PrayedOn.Remove(shownDate);
            if (prayed) prayer.PrayedOn.Add(shownDate);
        });
        return true;
    }

    /// <summary>기도 모드를 마쳤을 때: 본 제목은 오늘 기도함, 없으면 날짜만 기록.</summary>
    public Task FinishSessionAsync(IReadOnlyCollection<Guid> ids)
    {
        var today = Today;
        return MutateAsync(d =>
        {
            var targets = d.Prayers.Where(p => ids.Contains(p.Id)).ToList();
            foreach (var p in targets)
                if (!p.PrayedOn.Contains(today)) p.PrayedOn.Add(today);
            if (targets.Count == 0 && !d.FreeDays.Contains(today)) d.FreeDays.Add(today);
        });
    }

    public Task SaveReminderAsync(Reminder reminder)
    {
        if (reminder.Enabled && reminder.Days.Count == 0)
            throw new ArgumentException("알림을 켜려면 요일을 하나 이상 골라 주세요.");
        var saved = new Reminder
        {
            Id = reminder.Id,
            Title = string.IsNullOrWhiteSpace(reminder.Title) ? "기도 시간" : reminder.Title.Trim(),
            Time = reminder.Time,
            Days = reminder.Days.Distinct().Order().ToList(),
            Enabled = reminder.Enabled
        };
        return MutateAsync(d =>
        {
            var index = d.Reminders.FindIndex(r => r.Id == saved.Id);
            if (index < 0) d.Reminders.Add(saved);
            else d.Reminders[index] = saved;
        });
    }

    public Task DeleteReminderAsync(Guid id) => MutateAsync(d => d.Reminders.RemoveAll(r => r.Id == id));
}
