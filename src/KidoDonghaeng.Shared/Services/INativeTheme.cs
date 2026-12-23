namespace KidoDonghaeng.Shared.Services;

/// <summary>웹 화면 밖의 영역(상태 표시줄 등)에 테마를 맞춘다. 웹에서는 할 일이 없다.</summary>
public interface INativeTheme
{
    /// <param name="preference">a~l | system</param>
    /// <param name="theme">실제로 적용된 dark | light</param>
    /// <param name="background">적용된 배경색(#RRGGBB)</param>
    void Apply(string preference, string theme, string background);
}

public sealed class NoNativeTheme : INativeTheme
{
    public void Apply(string preference, string theme, string background) { }
}
