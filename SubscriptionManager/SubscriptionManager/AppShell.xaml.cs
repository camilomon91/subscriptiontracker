using SubscriptionManager.Models;
using SubscriptionManager.Services;

namespace SubscriptionManager;

public partial class AppShell : Shell
{
    public AppShell()
    {
        InitializeComponent();
        var trackerService = ServiceHelper.GetService<ITrackerService>();
        TeamTab.IsVisible = trackerService.CurrentSession?.Role == UserRole.Manager;
    }
}
