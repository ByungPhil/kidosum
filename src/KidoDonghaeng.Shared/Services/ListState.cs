using KidoDonghaeng.Shared.Models;

namespace KidoDonghaeng.Shared.Services;

/// <summary>상세에 다녀와도 유지되는 목록 선택.</summary>
public sealed class ListState
{
    public PrayerStatus Status { get; set; }
    public string? Category { get; set; }
    public string Query { get; set; } = "";
}
