using System.Collections.ObjectModel;
using System.Windows.Input;
using SubscriptionManager.Models;
using SubscriptionManager.Services;

namespace SubscriptionManager.ViewModels;

public sealed class SubscriptionsViewModel : BaseViewModel
{
    private readonly ITrackerService _trackerService;
    private string _searchText = string.Empty;
    private SubscriptionCategory? _selectedCategoryFilter;
    private SubscriptionItem? _selectedSubscription;
    private string _name = string.Empty;
    private SubscriptionCategory? _selectedCategory;
    private decimal _amount;
    private int _billingFrequencyDays = 30;
    private DateTime _nextBillingDate = DateTime.Today;
    private bool _isBusinessExpense;
    private string _notes = string.Empty;

    public SubscriptionsViewModel(ITrackerService trackerService)
    {
        _trackerService = trackerService;
        Subscriptions = new ObservableCollection<SubscriptionItem>();
        CategoryOptions = new ObservableCollection<SubscriptionCategory>(Enum.GetValues<SubscriptionCategory>());
        FrequencyOptions = new ObservableCollection<int>([30, 14, 7]);
        FilterOptions = new ObservableCollection<string>(["All", .. Enum.GetNames<SubscriptionCategory>()]);
        SaveCommand = new Command(async () => await SaveAsync());
        ModifySubscriptionCommand = new Command<SubscriptionItem>(ModifySubscription);
        DeleteSubscriptionCommand = new Command<SubscriptionItem>(async subscription => await DeleteSubscriptionAsync(subscription));
        ClearCommand = new Command(ClearForm);
    }

    public ObservableCollection<SubscriptionItem> Subscriptions { get; }

    public ObservableCollection<SubscriptionCategory> CategoryOptions { get; }

    public ObservableCollection<int> FrequencyOptions { get; }

    public ObservableCollection<string> FilterOptions { get; }

    public ICommand SaveCommand { get; }

    public ICommand ModifySubscriptionCommand { get; }

    public ICommand DeleteSubscriptionCommand { get; }

    public ICommand ClearCommand { get; }

    public string SearchText
    {
        get => _searchText;
        set
        {
            if (SetProperty(ref _searchText, value))
            {
                _ = LoadAsync();
            }
        }
    }

    public string SelectedFilter
    {
        get => _selectedCategoryFilter?.ToString() ?? "All";
        set
        {
            _selectedCategoryFilter = value == "All" ? null : Enum.Parse<SubscriptionCategory>(value);
            OnPropertyChanged();
            _ = LoadAsync();
        }
    }

    public SubscriptionItem? SelectedSubscription
    {
        get => _selectedSubscription;
        set
        {
            if (SetProperty(ref _selectedSubscription, value) && value is not null)
            {
                Name = value.Name;
                SelectedCategory = value.Category;
                Amount = value.MonthlyAmount;
                BillingFrequencyDays = value.BillingFrequencyDays;
                NextBillingDate = value.NextBillingDate;
                IsBusinessExpense = value.IsBusinessExpense;
                Notes = value.Notes;
                OnPropertyChanged(nameof(SaveButtonText));
            }
        }
    }

    public string SaveButtonText => SelectedSubscription is null ? "Add subscription" : "Update subscription";

    public string Name
    {
        get => _name;
        set => SetProperty(ref _name, value);
    }

    public SubscriptionCategory? SelectedCategory
    {
        get => _selectedCategory;
        set => SetProperty(ref _selectedCategory, value);
    }

    public decimal Amount
    {
        get => _amount;
        set => SetProperty(ref _amount, value);
    }

    public int BillingFrequencyDays
    {
        get => _billingFrequencyDays;
        set => SetProperty(ref _billingFrequencyDays, value);
    }

    public DateTime NextBillingDate
    {
        get => _nextBillingDate;
        set => SetProperty(ref _nextBillingDate, value);
    }

    public bool IsBusinessExpense
    {
        get => _isBusinessExpense;
        set => SetProperty(ref _isBusinessExpense, value);
    }

    public string Notes
    {
        get => _notes;
        set => SetProperty(ref _notes, value);
    }

    public async Task LoadAsync()
    {
        var subscriptions = await _trackerService.GetSubscriptionsAsync(SearchText, _selectedCategoryFilter);
        ReplaceCollection(Subscriptions, subscriptions);
        StatusMessage = subscriptions.Count == 0
            ? "No subscriptions match that filter."
            : $"{subscriptions.Count} subscription{(subscriptions.Count == 1 ? string.Empty : "s")}.";
    }

    private async Task SaveAsync()
    {
        if (string.IsNullOrWhiteSpace(Name) || Amount <= 0)
        {
            StatusMessage = "Enter a name and amount before saving.";
            return;
        }

        if (SelectedCategory is null)
        {
            StatusMessage = "Choose a category.";
            return;
        }

        if (!FrequencyOptions.Contains(BillingFrequencyDays))
        {
            StatusMessage = "Choose a billing frequency.";
            return;
        }

        var subscription = new SubscriptionItem
        {
            Id = SelectedSubscription?.Id ?? Guid.NewGuid().ToString("N"),
            Name = Name,
            Category = SelectedCategory.Value,
            MonthlyAmount = Amount,
            BillingFrequencyDays = BillingFrequencyDays,
            NextBillingDate = NextBillingDate,
            IsBusinessExpense = IsBusinessExpense,
            Notes = Notes
        };

        await _trackerService.UpsertSubscriptionAsync(subscription);
        StatusMessage = SelectedSubscription is null
            ? $"{subscription.Name} saved."
            : $"{subscription.Name} updated.";
        ClearForm();
        await LoadAsync();
    }

    private void ModifySubscription(SubscriptionItem? subscription)
    {
        if (subscription is null)
        {
            return;
        }

        SelectedSubscription = subscription;
        StatusMessage = $"Editing {subscription.Name}";
    }

    private async Task DeleteSubscriptionAsync(SubscriptionItem? subscription)
    {
        if (subscription is null)
        {
            return;
        }

        await _trackerService.DeleteSubscriptionAsync(subscription.Id);
        StatusMessage = $"{subscription.Name} removed.";
        if (SelectedSubscription?.Id == subscription.Id)
        {
            ClearForm();
        }

        await LoadAsync();
    }

    private void ClearForm()
    {
        _selectedSubscription = null;
        OnPropertyChanged(nameof(SelectedSubscription));
        OnPropertyChanged(nameof(SaveButtonText));
        Name = string.Empty;
        SelectedCategory = null;
        Amount = 0;
        BillingFrequencyDays = 30;
        NextBillingDate = DateTime.Today;
        IsBusinessExpense = false;
        Notes = string.Empty;
    }
}
