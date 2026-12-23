using KidoDonghaeng.Shared.Models;

namespace KidoDonghaeng.Shared.Services;

public sealed record NotificationResult(bool Ok, string Message);

public interface INotificationService
{
    bool IsSupported { get; }
    /// <summary>알림 화면에 항상 보이는 안내.</summary>
    string Notice { get; }
    /// <summary>저장된 알림을 기기 예약에 반영한다.</summary>
    /// <param name="replaceAll">설정을 바꿨을 때만 true. false면 빠진 예약만 보충한다.</param>
    Task<NotificationResult> SyncAsync(IReadOnlyList<Reminder> reminders, bool askPermission, bool replaceAll);
}

public sealed class UnsupportedNotificationService(string notice) : INotificationService
{
    public bool IsSupported => false;
    public string Notice => notice;
    public Task<NotificationResult> SyncAsync(IReadOnlyList<Reminder> reminders, bool askPermission, bool replaceAll) =>
        Task.FromResult(new NotificationResult(false, notice));
}
