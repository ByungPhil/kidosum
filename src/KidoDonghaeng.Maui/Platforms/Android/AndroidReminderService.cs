using KidoDonghaeng.Shared.Models;
using KidoDonghaeng.Shared.Services;
using Plugin.LocalNotification;
using Plugin.LocalNotification.Core.Models;
using Plugin.LocalNotification.Core.Models.AndroidOption;
using INotificationService = KidoDonghaeng.Shared.Services.INotificationService;

namespace KidoDonghaeng.Maui;

/// <summary>알림마다 요일별로 매주 반복 예약한다. 잠금화면에 기도 내용은 넣지 않는다.</summary>
public sealed class AndroidReminderService : INotificationService
{
    private readonly SemaphoreSlim _gate = new(1, 1);

    public bool IsSupported => true;

    public string Notice => "Android 알림은 절전 상태에 따라 몇 분 늦을 수 있습니다. 처음 켤 때 알림 권한을 허용해 주세요.";

    public async Task<NotificationResult> SyncAsync(IReadOnlyList<Reminder> reminders, bool askPermission, bool replaceAll)
    {
        await _gate.WaitAsync();
        try
        {
            var center = LocalNotificationCenter.Current;
            // 전체 취소는 설정을 바꿨을 때만. 앱을 열 때 하면 오늘 알림이 밀리거나 떠 있는 알림이 사라진다.
            if (replaceAll) center.CancelAll();

            var wanted = ReminderPlan.Build(reminders);
            var pending = replaceAll
                ? []
                : (await center.GetPendingNotificationList())
                    .Select(n => new PendingAlarm(n.NotificationId, n.ReturningData, n.Schedule?.NotifyTime?.LocalDateTime))
                    .ToList();
            var now = DateTime.Now;
            var (schedule, cancel) = ReminderPlan.Diff(wanted, pending, now);
            if (cancel.Count > 0) center.Cancel([.. cancel]);

            if (wanted.Count == 0) return new NotificationResult(true, "알림을 모두 껐습니다");

            if (!await center.AreNotificationsEnabled()
                && (!askPermission || !await center.RequestNotificationPermission()))
                return new NotificationResult(false, "알림 권한이 꺼져 있어 울리지 않습니다. 기기 설정에서 허용해 주세요.");

            var failed = 0;
            foreach (var alarm in schedule)
            {
                var ok = await center.Show(new NotificationRequest
                {
                    NotificationId = alarm.Id,
                    Title = alarm.Title,
                    Description = "잠시 함께 기도할 시간이에요.",
                    ReturningData = alarm.Signature,
                    Schedule = new NotificationRequestSchedule
                    {
                        NotifyTime = alarm.NextAfter(now),
                        RepeatType = NotificationRepeat.Weekly,
                        Android = new AndroidScheduleOptions { ScheduleMode = AndroidScheduleMode.InexactAllowWhileIdle }
                    }
                });
                if (!ok) failed++;
            }

            return failed == 0
                ? new NotificationResult(true, "알림을 예약했습니다")
                : new NotificationResult(false, "일부 알림을 예약하지 못했습니다. 시간을 다시 저장해 주세요.");
        }
        finally { _gate.Release(); }
    }
}
