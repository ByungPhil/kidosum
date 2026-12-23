using KidoDonghaeng.Shared.Services;
using Microsoft.Extensions.Logging;
#if ANDROID
using Plugin.LocalNotification;
using INotificationService = KidoDonghaeng.Shared.Services.INotificationService;
#endif

namespace KidoDonghaeng.Maui;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder.UseMauiApp<App>();
#if ANDROID
        builder.UseLocalNotification();
#endif

        builder.Services.AddMauiBlazorWebView();
        builder.Services.AddKidoShared();
        builder.Services.AddSingleton<INativeTheme, MauiNativeTheme>();
        builder.Services.AddSingleton<IDataStorage>(_ => new FileDataStorage(FileSystem.AppDataDirectory));
#if ANDROID
        builder.Services.AddSingleton<INotificationService, AndroidReminderService>();
#else
        builder.Services.AddSingleton<INotificationService>(_ => new UnsupportedNotificationService(
            "Windows 버전에서는 알림이 울리지 않습니다. 설정만 저장됩니다."));
#endif

#if DEBUG
        builder.Services.AddBlazorWebViewDeveloperTools();
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }
}
