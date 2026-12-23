using Microsoft.Extensions.DependencyInjection;

namespace KidoDonghaeng.Shared.Services;

public static class ServiceRegistration
{
    /// <summary>IDataStorage와 INotificationService는 각 호스트가 등록한다.</summary>
    public static IServiceCollection AddKidoShared(this IServiceCollection services)
    {
        services.AddScoped<PrayerStore>();
        services.AddScoped<ToastService>();
        services.AddScoped<ReminderSync>();
        services.AddScoped<ListState>();
        services.AddSingleton<INativeTheme, NoNativeTheme>();
        services.AddSingleton<AppSignals>();
        services.AddSingleton(TimeProvider.System);
        return services;
    }
}
