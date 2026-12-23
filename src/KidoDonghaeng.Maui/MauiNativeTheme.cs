using KidoDonghaeng.Shared.Services;

namespace KidoDonghaeng.Maui;

public sealed class MauiNativeTheme : INativeTheme
{
    public void Apply(string preference, string theme, string background) => MainThread.BeginInvokeOnMainThread(() =>
    {
        var light = theme == "light";
        if (Application.Current is not { } app) return;

        // "system"일 때 Unspecified여야 WebView가 기기 설정 변화를 따라간다.
        app.UserAppTheme = preference == "system" ? AppTheme.Unspecified : light ? AppTheme.Light : AppTheme.Dark;
        if (app.Windows.FirstOrDefault()?.Page is { } page)
            page.BackgroundColor = Color.FromArgb(background.Length > 0 ? background : light ? "#F3F4F9" : "#0F1220");

#if ANDROID
        if (Platform.CurrentActivity?.Window is { } window &&
            AndroidX.Core.View.WindowCompat.GetInsetsController(window, window.DecorView) is { } bars)
        {
            bars.AppearanceLightStatusBars = light;
            bars.AppearanceLightNavigationBars = light;
        }
#endif
    });
}
