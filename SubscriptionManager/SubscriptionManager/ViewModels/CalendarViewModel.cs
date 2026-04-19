using System.Collections.ObjectModel;
using SubscriptionManager.Models;
using SubscriptionManager.Services;

namespace SubscriptionManager.ViewModels;

public sealed class CalendarViewModel : BaseViewModel
{
    private readonly ITrackerService _trackerService;

    public CalendarViewModel(ITrackerService trackerService)
    {
        _trackerService = trackerService;
        CalendarItems = new ObservableCollection<SubscriptionItem>();
    }

    public ObservableCollection<SubscriptionItem> CalendarItems { get; }

    public async Task LoadAsync()
    {
        var items = await _trackerService.GetCalendarSubscriptionsAsync();
        ReplaceCollection(CalendarItems, items);
        StatusMessage = items.Count == 0
            ? "No upcoming charges this month."
            : $"{items.Count} billing date{(items.Count == 1 ? string.Empty : "s")} this month.";
    }
}
