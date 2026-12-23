namespace KidoDonghaeng.Shared.Services;

/// <summary>시각 차이로 남은 시간을 계산해, 화면이 잠시 멈춰도 어긋나지 않는다.</summary>
public sealed class PrayerTimer(TimeProvider clock)
{
    private TimeSpan _elapsed;
    private DateTimeOffset? _startedAt;

    public TimeSpan Duration { get; private set; } = TimeSpan.FromMinutes(5);
    public bool IsRunning => _startedAt is not null && Remaining > TimeSpan.Zero;
    public bool IsFinished => Remaining == TimeSpan.Zero;

    public TimeSpan Remaining
    {
        get
        {
            var used = _elapsed + (_startedAt is { } s ? clock.GetUtcNow() - s : TimeSpan.Zero);
            return used >= Duration ? TimeSpan.Zero : Duration - used;
        }
    }

    public void Start(TimeSpan duration)
    {
        Duration = duration;
        _elapsed = TimeSpan.Zero;
        _startedAt = clock.GetUtcNow();
    }

    public void Pause()
    {
        if (_startedAt is not { } s) return;
        _elapsed += clock.GetUtcNow() - s;
        _startedAt = null;
    }

    public void Resume() => _startedAt ??= clock.GetUtcNow();
}
