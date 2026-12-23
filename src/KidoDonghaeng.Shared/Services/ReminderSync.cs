using KidoDonghaeng.Shared.Models;

namespace KidoDonghaeng.Shared.Services;

/// <summary>예약을 실행하고 마지막 결과를 화면이 볼 수 있게 보관한다.</summary>
public sealed class ReminderSync(INotificationService notifications)
{
    public NotificationResult? Last { get; private set; }
    public bool Failed => notifications.IsSupported && Last is { Ok: false };

    public async Task<NotificationResult> RunAsync(IReadOnlyList<Reminder> reminders, bool askPermission, bool replaceAll)
    {
        try
        {
            Last = await notifications.SyncAsync(reminders, askPermission, replaceAll);
        }
        catch (Exception)
        {
            Last = new NotificationResult(false, "기기에 알림을 예약하지 못했습니다. 알림은 울리지 않을 수 있습니다.");
        }
        return Last;
    }
}
