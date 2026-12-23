using KidoDonghaeng.Shared.Models;
using KidoDonghaeng.Shared.Services;

namespace KidoDonghaeng.Tests;

public sealed class FakeClock : TimeProvider
{
    public DateTimeOffset Now = new(2026, 12, 22, 9, 0, 0, TimeSpan.Zero); // 화요일
    public override DateTimeOffset GetUtcNow() => Now;
    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
}

public sealed class MemoryStorage : IDataStorage
{
    public string? Main, Backup;
    public List<string> Corrupt = [];
    public bool FailWrite, FailRead, FailPreserve;

    public Task<string?> ReadAsync() => FailRead ? Task.FromException<string?>(new IOException()) : Task.FromResult(Main);
    public Task<string?> ReadBackupAsync() => Task.FromResult(Backup);
    public Task WriteAsync(string json, bool updateBackup = true)
    {
        if (FailWrite) return Task.FromException(new IOException());
        if (updateBackup && Main is not null) Backup = Main;
        Main = json;
        return Task.CompletedTask;
    }
    public Task PreserveCorruptAsync(string content)
    {
        if (FailPreserve) return Task.FromException(new IOException());
        Corrupt.Add(content);
        return Task.CompletedTask;
    }
}

public class CoreTests
{
    private readonly FakeClock _clock = new();
    private readonly MemoryStorage _storage = new();

    private PrayerStore NewStore() => new(_storage, _clock);

    private static PrayerDraft Draft(string title = "어머니 회복", params DayOfWeek[] days) =>
        new(title, "내용", "가족", "어머니", days);

    [Fact]
    public async Task FirstRun_HasNoData_AndDoesNotWrite()
    {
        var store = NewStore();
        await store.InitializeAsync();
        Assert.Empty(store.Data.Prayers);
        Assert.Empty(store.Data.Reminders);
        Assert.Null(_storage.Main);
        Assert.Null(store.LoadWarning);
    }

    [Fact]
    public async Task Journey_PersistsAcrossReload()
    {
        var store = NewStore();
        var id = await store.AddPrayerAsync(Draft("  어머니 회복  "));
        Assert.Single(PrayerRules.TodayList(store.Data.Prayers, store.Today));

        await store.SetPrayedAsync(id, true, store.Today);
        await store.SetPrayedAsync(id, true, store.Today);
        Assert.Single(store.Find(id)!.PrayedOn);

        await store.AddEntryAsync(id, EntryType.News, "재활 시작");
        Assert.Equal(PrayerStatus.Praying, store.Find(id)!.Status);
        await store.AddEntryAsync(id, EntryType.Answer, "회복");
        Assert.Equal(PrayerStatus.Answered, store.Find(id)!.Status);
        Assert.Empty(PrayerRules.TodayList(store.Data.Prayers, store.Today));
        await store.AddEntryAsync(id, EntryType.Thanks, "감사");

        var reloaded = NewStore();
        await reloaded.InitializeAsync();
        var p = reloaded.Find(id)!;
        Assert.Equal("어머니 회복", p.Title);
        Assert.Equal(PrayerStatus.Thanks, p.Status);
        Assert.Equal(3, p.Entries.Count);
        Assert.Equal(reloaded.Today, Assert.Single(p.PrayedOn));
    }

    [Fact]
    public async Task ArchiveRestoreReopen()
    {
        var store = NewStore();
        var id = await store.AddPrayerAsync(Draft());
        await store.AddEntryAsync(id, EntryType.Answer, "");
        await store.AddEntryAsync(id, EntryType.News, "이후 소식");
        Assert.Equal(PrayerStatus.Answered, store.Find(id)!.Status);
        await store.ArchiveAsync(id);
        await Assert.ThrowsAsync<InvalidOperationException>(() => store.AddEntryAsync(id, EntryType.News, "x"));
        await store.RestoreAsync(id);
        Assert.Equal(PrayerStatus.Answered, store.Find(id)!.Status);
        await store.ReopenAsync(id);
        Assert.Equal(PrayerStatus.Praying, store.Find(id)!.Status);
        Assert.Equal(2, store.Find(id)!.Entries.Count);
    }

    [Fact]
    public async Task TodayList_RespectsWeekday()
    {
        var store = NewStore();
        await store.AddPrayerAsync(Draft("매일"));
        await store.AddPrayerAsync(Draft("화요일", DayOfWeek.Tuesday));
        await store.AddPrayerAsync(Draft("수요일", DayOfWeek.Wednesday));
        Assert.Equal(["매일", "화요일"], PrayerRules.TodayList(store.Data.Prayers, store.Today).Select(p => p.Title).Order());
    }

    [Fact]
    public async Task UpdateDeleteAndFilter_KeepsPrayedDays()
    {
        var store = NewStore();
        var id = await store.AddPrayerAsync(Draft());
        await store.UpdatePrayerAsync(id, new PrayerDraft("새 직장", "", "직장", "", []));
        Assert.Single(PrayerRules.Filter(store.Data.Prayers, PrayerStatus.Praying, "직장", "직장"));
        Assert.Empty(PrayerRules.Filter(store.Data.Prayers, PrayerStatus.Praying, "가족", null));
        await Assert.ThrowsAsync<ArgumentException>(() => store.UpdatePrayerAsync(id, Draft("   ")));
        Assert.Equal("새 직장", store.Find(id)!.Title);

        await store.SetPrayedAsync(id, true, store.Today);
        await store.DeletePrayerAsync(id);
        Assert.Empty(store.Data.Prayers);
        Assert.Contains(store.Today, PrayerRules.PrayedDays(store.Data));
    }

    [Fact]
    public async Task Session_MarksSeenPrayers_OrFreeDay()
    {
        var store = NewStore();
        await store.FinishSessionAsync([]);
        Assert.Single(store.Data.FreeDays);
        var id = await store.AddPrayerAsync(Draft());
        await store.FinishSessionAsync([id]);
        Assert.Single(store.Find(id)!.PrayedOn);
        Assert.Single(PrayerRules.PrayedDays(store.Data));
    }

    [Fact]
    public async Task FailedSave_LeavesMemoryUnchanged()
    {
        var store = NewStore();
        var id = await store.AddPrayerAsync(Draft());
        _storage.FailWrite = true;
        await Assert.ThrowsAsync<IOException>(() => store.ArchiveAsync(id));
        Assert.Equal(PrayerStatus.Praying, store.Find(id)!.Status);
    }

    [Fact]
    public async Task Corrupt_RestoresBackup_AndPreservesOriginal()
    {
        var first = NewStore();
        await first.AddPrayerAsync(Draft("하나"));
        await first.AddPrayerAsync(Draft("둘"));
        _storage.Main = "{broken";

        var store = NewStore();
        await store.InitializeAsync();
        Assert.Equal("하나", Assert.Single(store.Data.Prayers).Title);
        Assert.Contains("{broken", _storage.Corrupt);
        Assert.DoesNotContain("{broken", _storage.Backup);
        Assert.NotNull(store.LoadWarning);
        Assert.False(store.IsReadOnly);
    }

    [Theory]
    [InlineData("{broken")]
    [InlineData("{}")]
    [InlineData("{\"Version\":1,\"Prayers\":[null]}")]
    public async Task Corrupt_WithoutBackup_PreservesOriginal(string bad)
    {
        _storage.Main = bad;
        var store = NewStore();
        await store.InitializeAsync();
        Assert.Empty(store.Data.Prayers);
        Assert.Contains(bad, _storage.Corrupt);
    }

    [Theory]
    [InlineData(true, false, "{broken")]
    [InlineData(false, true, "{broken")]
    [InlineData(false, false, "{\"Version\":99}")]
    public async Task UnsafeLoad_BlocksWriting(bool failRead, bool failPreserve, string main)
    {
        _storage.Main = main;
        _storage.FailRead = failRead;
        _storage.FailPreserve = failPreserve;
        var store = NewStore();
        await store.InitializeAsync();
        Assert.True(store.IsReadOnly);
        await Assert.ThrowsAsync<InvalidOperationException>(() => store.AddPrayerAsync(Draft()));
        Assert.Equal(main, _storage.Main);
    }

    [Fact]
    public async Task Reminder_RequiresDayWhenEnabled_AndRoundTrips()
    {
        var store = NewStore();
        Assert.Throws<ArgumentException>(() => { _ = store.SaveReminderAsync(new Reminder { Enabled = true }); });
        var r = new Reminder { Time = new(22, 30), Days = [DayOfWeek.Friday], Enabled = true };
        await store.SaveReminderAsync(r);
        var reloaded = NewStore();
        await reloaded.InitializeAsync();
        var saved = Assert.Single(reloaded.Data.Reminders);
        Assert.Equal(new TimeOnly(22, 30), saved.Time);
        Assert.Equal("기도 시간", saved.Title);
        await reloaded.DeleteReminderAsync(r.Id);
        Assert.Empty(reloaded.Data.Reminders);
    }

    [Fact]
    public void Timer_PauseResumeFinish()
    {
        var timer = new PrayerTimer(_clock);
        timer.Start(TimeSpan.FromMinutes(3));
        _clock.Now += TimeSpan.FromMinutes(1);
        timer.Pause();
        _clock.Now += TimeSpan.FromMinutes(10);
        Assert.Equal(TimeSpan.FromMinutes(2), timer.Remaining);
        Assert.False(timer.IsRunning);
        timer.Resume();
        _clock.Now += TimeSpan.FromMinutes(5);
        Assert.Equal(TimeSpan.Zero, timer.Remaining);
        Assert.True(timer.IsFinished);
        Assert.False(timer.IsRunning);
    }

    [Fact]
    public async Task FileStorage_WritesAtomically_WithBackup()
    {
        var dir = Path.Combine(Path.GetTempPath(), "kido-test-" + Guid.NewGuid().ToString("N"));
        try
        {
            var storage = new FileDataStorage(dir);
            Assert.Null(await storage.ReadAsync());
            await storage.WriteAsync("one");
            await storage.WriteAsync("two");
            await storage.PreserveCorruptAsync("bad");
            Assert.Equal("two", await storage.ReadAsync());
            Assert.Equal("one", await storage.ReadBackupAsync());
            Assert.Single(Directory.GetFiles(dir, "*.corrupt-*"));
            Assert.Empty(Directory.GetFiles(dir, "*.tmp"));
        }
        finally { Directory.Delete(dir, true); }
    }

    [Theory]
    [InlineData(PrayerStatus.Praying)]
    [InlineData(PrayerStatus.Answered)]
    public async Task Restore_ReturnsStatusBeforeArchive(PrayerStatus before)
    {
        var store = NewStore();
        var id = await store.AddPrayerAsync(Draft());
        await store.AddEntryAsync(id, EntryType.Answer, "");
        if (before == PrayerStatus.Praying) await store.ReopenAsync(id);
        await store.ArchiveAsync(id);
        await store.ArchiveAsync(id);
        var reloaded = NewStore();
        await reloaded.InitializeAsync();
        await reloaded.RestoreAsync(id);
        Assert.Equal(before, reloaded.Find(id)!.Status);
    }

    [Fact]
    public void Restore_OldData_UsesEntries()
    {
        var p = new Prayer { Status = PrayerStatus.Archived, Entries = [new JourneyEntry { Type = EntryType.Thanks }] };
        PrayerRules.Restore(p);
        Assert.Equal(PrayerStatus.Thanks, p.Status);
    }

    [Fact]
    public async Task SetPrayed_AfterMidnight_DoesNotRecord()
    {
        var store = NewStore();
        var id = await store.AddPrayerAsync(Draft());
        var shown = store.Today;
        _clock.Now += TimeSpan.FromDays(1);
        Assert.False(await store.SetPrayedAsync(id, true, shown));
        Assert.Empty(store.Find(id)!.PrayedOn);
    }

    [Fact]
    public async Task TwoWindows_DoNotOverwriteEachOther()
    {
        var a = NewStore();
        var b = NewStore();
        await a.InitializeAsync();
        await b.InitializeAsync();
        await a.AddPrayerAsync(Draft("A"));
        await b.AddPrayerAsync(Draft("B"));
        Assert.Equal(2, b.Data.Prayers.Count);
        await a.ReloadAsync();
        Assert.Equal(2, a.Data.Prayers.Count);
    }

    [Fact]
    public async Task FileStorage_RecoveryWrite_KeepsBackup()
    {
        var dir = Path.Combine(Path.GetTempPath(), "kido-test-" + Guid.NewGuid().ToString("N"));
        try
        {
            var storage = new FileDataStorage(dir);
            await storage.WriteAsync("good");
            await storage.WriteAsync("broken");
            await storage.WriteAsync("restored", updateBackup: false);
            Assert.Equal("restored", await storage.ReadAsync());
            Assert.Equal("good", await storage.ReadBackupAsync());
        }
        finally { Directory.Delete(dir, true); }
    }

    [Fact]
    public void ReminderPlan_OnlyFillsMissing()
    {
        var reminder = new Reminder { Title = "아침", Time = new(6, 30), Days = [DayOfWeek.Tuesday, DayOfWeek.Friday], Enabled = true };
        var wanted = ReminderPlan.Build([reminder]);
        Assert.Equal(wanted, ReminderPlan.Build([reminder]));
        var now = new DateTime(2026, 12, 22, 6, 33, 0); // 화요일, 알림이 3분 늦는 중
        var pending = wanted.Select(w => new PendingAlarm(w.Id, w.Signature, now.Date + w.Time.ToTimeSpan())).ToList();
        Assert.Empty(ReminderPlan.Diff(wanted, pending, now).Schedule);
        Assert.Equal(wanted[1], Assert.Single(ReminderPlan.Diff(wanted, [pending[0]], now).Schedule));
        Assert.Equal(2, ReminderPlan.Diff(wanted, pending, now.AddHours(2)).Schedule.Count);
        Assert.Equal(2, ReminderPlan.Diff([], pending, now).Cancel.Count);
        reminder.Time = new(7, 0);
        Assert.Equal(2, ReminderPlan.Diff(ReminderPlan.Build([reminder]), pending, now).Schedule.Count);
        Assert.Equal(new DateTime(2026, 12, 29, 6, 30, 0), wanted[0].NextAfter(now));
    }

    [Fact]
    public async Task ReminderSync_ReportsFailure()
    {
        var sync = new ReminderSync(new ThrowingNotifications());
        var result = await sync.RunAsync([], false, false);
        Assert.False(result.Ok);
        Assert.True(sync.Failed);
    }

    private sealed class ThrowingNotifications : INotificationService
    {
        public bool IsSupported => true;
        public string Notice => "";
        public Task<NotificationResult> SyncAsync(IReadOnlyList<Reminder> reminders, bool askPermission, bool replaceAll) =>
            throw new InvalidOperationException();
    }
}
