using Microsoft.Extensions.Logging;
using SubscriptionManager.Pages;
using SubscriptionManager.Services;
using SubscriptionManager.ViewModels;

namespace SubscriptionManager;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
            });

        builder.Services.AddSingleton<IThemeService, ThemeService>();
        builder.Services.AddSingleton<IFirebaseAuthService, FirebaseAuthService>();
        builder.Services.AddSingleton<IFirebaseSyncService, FirebaseSyncService>();
        builder.Services.AddSingleton<ITrackerService, TrackerService>();

        builder.Services.AddTransient<LoginViewModel>();
        builder.Services.AddTransient<DashboardViewModel>();
        builder.Services.AddTransient<SubscriptionsViewModel>();
        builder.Services.AddTransient<CalendarViewModel>();
        builder.Services.AddTransient<TeamViewModel>();
        builder.Services.AddTransient<SettingsViewModel>();

        builder.Services.AddTransient<LoginPage>();
        builder.Services.AddTransient<DashboardPage>();
        builder.Services.AddTransient<SubscriptionsPage>();
        builder.Services.AddTransient<CalendarPage>();
        builder.Services.AddTransient<TeamPage>();
        builder.Services.AddTransient<SettingsPage>();
        builder.Services.AddTransient<SplashPage>();

#if DEBUG
        builder.Logging.AddDebug();
#endif

        var app = builder.Build();
        ServiceHelper.Services = app.Services;
        return app;
    }
}
