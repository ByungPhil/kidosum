namespace KidoDonghaeng.Shared.Services;

/// <summary>플랫폼별 저장소. 쓰기는 직전 본을 백업으로 남겨야 한다.</summary>
public interface IDataStorage
{
    Task<string?> ReadAsync();
    Task<string?> ReadBackupAsync();
    /// <param name="updateBackup">false면 기존 백업을 건드리지 않는다(복구할 때).</param>
    Task WriteAsync(string json, bool updateBackup = true);
    /// <summary>손상된 원본을 덮어쓰이지 않는 곳에 복사해 둔다.</summary>
    Task PreserveCorruptAsync(string content);
}
