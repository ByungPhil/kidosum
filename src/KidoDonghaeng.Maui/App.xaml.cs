using KidoDonghaeng.Shared.Services;

namespace KidoDonghaeng.Maui;

public partial class App : Application
{
    public App()
    {
        InitializeComponent();
        UserAppTheme = AppTheme.Dark;
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        var window = new Window(new MainPage()) { Title = "기도숨", Width = 460, Height = 900 };
        window.Resumed += (_, _) => RaiseResumed();
        window.Activated += (_, _) => RaiseResumed();
        return window;
    }

    private static void RaiseResumed() =>
        IPlatformApplication.Current?.Services.GetService<AppSignals>()?.RaiseResumed();
}
