using SubscriptionManager.Models;
using SubscriptionManager.Pages;
using SubscriptionManager.Services;

namespace SubscriptionManager;

public partial class App : Application
{
    private readonly ITrackerService _trackerService;

    public App(ITrackerService trackerService)
    {
        InitializeComponent();
        _trackerService = trackerService;
        MainPage = new SplashPage();
        _ = ShowStartupAsync();
    }

    public async Task SignInAsync(AuthSession session)
    {
        await _trackerService.InitializeAsync(session);
        MainPage = new AppShell();
    }

    public void SignOut()
    {
        _trackerService.ClearSession();
        MainPage = CreateLoginPage();
    }

    private async Task ShowStartupAsync()
    {
        await Task.Delay(TimeSpan.FromSeconds(5));
        MainPage = CreateLoginPage();
    }

    private static NavigationPage CreateLoginPage()
    {
        return new NavigationPage(ServiceHelper.GetService<LoginPage>());
    }
}
