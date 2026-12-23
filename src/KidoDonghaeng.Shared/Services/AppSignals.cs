namespace KidoDonghaeng.Shared.Services;

/// <summary>앱 재활성화와 화면 갱신 신호.</summary>
public sealed class AppSignals
{
    public event Action? Resumed;
    public event Action? Refresh;

    public void RaiseResumed() => Resumed?.Invoke();
    public void RaiseRefresh() => Refresh?.Invoke();
}
