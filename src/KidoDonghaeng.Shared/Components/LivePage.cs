using KidoDonghaeng.Shared.Services;
using Microsoft.AspNetCore.Components;

namespace KidoDonghaeng.Shared.Components;

/// <summary>날짜 변경·재활성화·다른 창의 저장 때 다시 그리는 화면.</summary>
public abstract class LivePage : ComponentBase, IDisposable
{
    [Inject] private AppSignals Signals { get; set; } = default!;

    protected override void OnInitialized() => Signals.Refresh += OnRefresh;

    private void OnRefresh() => _ = InvokeAsync(StateHasChanged);

    public void Dispose() => Signals.Refresh -= OnRefresh;
}
