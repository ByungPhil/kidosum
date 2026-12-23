using KidoDonghaeng.Shared.Services;
using Microsoft.JSInterop;

namespace KidoDonghaeng.Web.Services;

/// <summary>브라우저 localStorage. 키 하나의 쓰기는 브라우저가 원자적으로 처리한다.</summary>
public sealed class LocalStorageDataStorage(IJSRuntime js) : IDataStorage
{
    private const string Key = "kido.data";
    private const string BackupKey = "kido.data.bak";

    public Task<string?> ReadAsync() => GetAsync(Key);

    public Task<string?> ReadBackupAsync() => GetAsync(BackupKey);

    public async Task WriteAsync(string json, bool updateBackup = true)
    {
        var previous = updateBackup ? await GetAsync(Key) : null;
        if (previous is not null) await SetAsync(BackupKey, previous);
        await SetAsync(Key, json);
    }

    public Task PreserveCorruptAsync(string content) => SetAsync($"kido.corrupt.{Guid.NewGuid():N}", content);

    private async Task<string?> GetAsync(string key) => await js.InvokeAsync<string?>("localStorage.getItem", key);

    private async Task SetAsync(string key, string value) => await js.InvokeVoidAsync("localStorage.setItem", key, value);
}
