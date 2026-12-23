using System.Text;

namespace KidoDonghaeng.Shared.Services;

/// <summary>JSON 파일 저장. 임시 파일에 쓴 뒤 교체하므로 중간에 꺼져도 원본이 남는다.</summary>
public sealed class FileDataStorage(string directory) : IDataStorage
{
    private readonly string _path = Path.Combine(directory, "kido-data.json");
    private string BackupPath => _path + ".bak";

    public Task<string?> ReadAsync() => ReadFileAsync(_path);

    public Task<string?> ReadBackupAsync() => ReadFileAsync(BackupPath);

    private static async Task<string?> ReadFileAsync(string path) =>
        File.Exists(path) ? await File.ReadAllTextAsync(path, Encoding.UTF8) : null;

    public async Task WriteAsync(string json, bool updateBackup = true)
    {
        Directory.CreateDirectory(directory);
        var temp = _path + ".tmp";
        await using (var stream = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            await stream.WriteAsync(Encoding.UTF8.GetBytes(json));
            stream.Flush(flushToDisk: true);
        }

        if (updateBackup && File.Exists(_path)) File.Replace(temp, _path, BackupPath);
        else File.Move(temp, _path, overwrite: true);
    }

    public async Task PreserveCorruptAsync(string content)
    {
        Directory.CreateDirectory(directory);
        var name = $"kido-data.corrupt-{DateTime.UtcNow:yyyyMMddHHmmssfff}-{Guid.NewGuid():N}.json";
        await File.WriteAllTextAsync(Path.Combine(directory, name), content, Encoding.UTF8);
    }
}
