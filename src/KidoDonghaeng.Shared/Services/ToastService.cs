namespace KidoDonghaeng.Shared.Services;

public sealed class ToastService
{
    private int _version;

    public string? Message { get; private set; }
    public bool IsError { get; private set; }
    public event Action? Changed;

    public void Show(string message, bool isError = false)
    {
        Message = message;
        IsError = isError;
        Changed?.Invoke();
        _ = ClearLaterAsync(++_version, isError ? 6000 : 2500);
    }

    private async Task ClearLaterAsync(int version, int delay)
    {
        await Task.Delay(delay);
        if (version != _version) return;
        Message = null;
        Changed?.Invoke();
    }

    /// <summary>작업 실패를 알리고 화면이 죽지 않게 한다.</summary>
    public async Task<bool> TryAsync(Func<Task> action, string? success = null)
    {
        try
        {
            await action();
            if (success is not null) Show(success);
            return true;
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            Show(ex.Message, true);
        }
        catch (Exception)
        {
            Show("저장하지 못했습니다. 저장 공간을 확인하고 다시 시도해 주세요.", true);
        }
        return false;
    }
}
