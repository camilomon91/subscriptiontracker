using System.Collections.ObjectModel;
using SubscriptionManager.Models;
using SubscriptionManager.Services;

namespace SubscriptionManager.ViewModels;

public sealed class DashboardViewModel : BaseViewModel
{
    private readonly ITrackerService _trackerService;
    private string _welcomeText = string.Empty;
    private string _monthlyTotalText = "$0.00";
    private string _teamTotalText = "$0.00";
    private string _summaryText = string.Empty;
    private bool _isManager;

    public DashboardViewModel(ITrackerService trackerService)
    {
        _trackerService = trackerService;
        UpcomingCharges = new ObservableCollection<ReminderItem>();
        TeamSummaries = new ObservableCollection<TeamSpendSummary>();
    }

    public ObservableCollection<ReminderItem> UpcomingCharges { get; }

    public ObservableCollection<TeamSpendSummary> TeamSummaries { get; }

    public string WelcomeText
    {
        get => _welcomeText;
        set => SetProperty(ref _welcomeText, value);
    }

    public string MonthlyTotalText
    {
        get => _monthlyTotalText;
        set => SetProperty(ref _monthlyTotalText, value);
    }

    public string TeamTotalText
    {
        get => _teamTotalText;
        set => SetProperty(ref _teamTotalText, value);
    }

    public string SummaryText
    {
        get => _summaryText;
        set => SetProperty(ref _summaryText, value);
    }

    public bool IsManager
    {
        get => _isManager;
        set => SetProperty(ref _isManager, value);
    }

    public async Task LoadAsync()
    {
        if (_trackerService.CurrentSession is null)
        {
            return;
        }

        var session = _trackerService.CurrentSession;
        var snapshot = await _trackerService.GetDashboardAsync();
        IsManager = session.Role == UserRole.Manager;
        WelcomeText = IsManager
            ? $"{session.DisplayName}'s team overview"
            : $"Hi, {session.DisplayName}";
        MonthlyTotalText = snapshot.MonthlyTotalText;
        TeamTotalText = snapshot.TeamMonthlyTotalText;
        SummaryText = $"{snapshot.ActiveSubscriptionCount} subscriptions • {snapshot.UpcomingChargeCount} upcoming reminders";

        ReplaceCollection(UpcomingCharges, snapshot.UpcomingCharges);
        ReplaceCollection(TeamSummaries, snapshot.TeamSummaries);
    }
}
