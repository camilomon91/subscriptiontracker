using SubscriptionManager.Models;

namespace SubscriptionManager.Services;

public interface ITrackerService
{
    AuthSession? CurrentSession { get; }
    Task InitializeAsync(AuthSession session);
    void ClearSession();
    Task<DashboardSnapshot> GetDashboardAsync();
    Task<IReadOnlyList<SubscriptionItem>> GetSubscriptionsAsync(string? search = null, SubscriptionCategory? category = null);
    Task<IReadOnlyList<SubscriptionItem>> GetCalendarSubscriptionsAsync();
    Task<IReadOnlyList<TeamMemberProfile>> GetTeamMembersAsync();
    Task<IReadOnlyList<SubscriptionItem>> GetManagedSubscriptionsAsync();
    Task UpsertSubscriptionAsync(SubscriptionItem subscription);
    Task DeleteSubscriptionAsync(string subscriptionId);
    Task UpsertTeamMemberAsync(TeamMemberProfile member, string? previousMemberId = null);
    Task RemoveTeamMemberAsync(string teamMemberId);
    Task<AppSettings> GetSettingsAsync();
    Task SaveSettingsAsync(AppSettings settings);
}

public sealed class TrackerService : ITrackerService
{
    private readonly IFirebaseSyncService _firebaseSync;
    private readonly IThemeService _themeService;
    private TrackerDataStore _store = new();
    private List<SubscriptionItem> _managedSubscriptions = [];

    public TrackerService(IFirebaseSyncService firebaseSync, IThemeService themeService)
    {
        _firebaseSync = firebaseSync;
        _themeService = themeService;
    }

    public AuthSession? CurrentSession { get; private set; }

    public async Task InitializeAsync(AuthSession session)
    {
        _store = await _firebaseSync.PullAsync(session) ?? CreateStore(session);

        CurrentSession = session;
        SyncProfileWithSession(session);
        EnsureStoreDefaults();
        ApplySettingsToSubscriptions();
        _themeService.ApplyTheme(_store.Settings.ThemePreference);

        await RefreshManagedSubscriptionsAsync();
        await SaveStoreAsync();
    }

    public void ClearSession()
    {
        CurrentSession = null;
        _store = new TrackerDataStore();
        _managedSubscriptions = [];
    }

    public async Task<DashboardSnapshot> GetDashboardAsync()
    {
        EnsureSignedIn();
        await RefreshManagedSubscriptionsAsync();

        var ownSubscriptions = GetOwnSubscriptions();
        var visibleSubscriptions = GetVisibleSubscriptions(ownSubscriptions);
        var snapshot = new DashboardSnapshot
        {
            CurrencySymbol = _store.Settings.CurrencySymbol,
            MonthlyTotal = ownSubscriptions.Sum(item => item.MonthlyEquivalent),
            TeamMonthlyTotal = CurrentSession!.Role == UserRole.Manager
                ? _managedSubscriptions
                    .Where(item => !IsCurrentUserEmail(item.OwnerEmail))
                    .Sum(item => item.MonthlyEquivalent)
                : 0
        };

        snapshot.UpcomingCharges = BuildReminders(visibleSubscriptions);
        snapshot.TeamSummaries = BuildTeamSummaries(visibleSubscriptions);
        snapshot.ActiveSubscriptionCount = visibleSubscriptions.Count;
        snapshot.UpcomingChargeCount = snapshot.UpcomingCharges.Count;

        return snapshot;
    }

    public Task<IReadOnlyList<SubscriptionItem>> GetSubscriptionsAsync(string? search = null, SubscriptionCategory? category = null)
    {
        EnsureSignedIn();

        IEnumerable<SubscriptionItem> subscriptions = GetOwnSubscriptions();

        if (!string.IsNullOrWhiteSpace(search))
        {
            subscriptions = subscriptions.Where(item =>
                item.Name.Contains(search, StringComparison.OrdinalIgnoreCase));
        }

        if (category.HasValue)
        {
            subscriptions = subscriptions.Where(item => item.Category == category.Value);
        }

        return Task.FromResult<IReadOnlyList<SubscriptionItem>>(subscriptions
            .OrderBy(item => item.NextBillingDate)
            .ToList());
    }

    public Task<IReadOnlyList<SubscriptionItem>> GetCalendarSubscriptionsAsync()
    {
        EnsureSignedIn();

        var today = DateTime.Today;
        var monthEnd = new DateTime(today.Year, today.Month, DateTime.DaysInMonth(today.Year, today.Month));
        var calendarItems = new List<SubscriptionItem>();

        foreach (var subscription in GetOwnSubscriptions())
        {
            var nextDate = subscription.NextBillingDate.Date;
            var everyDays = NormalizeFrequency(subscription.BillingFrequencyDays);

            while (nextDate < today)
            {
                nextDate = nextDate.AddDays(everyDays);
            }

            while (nextDate <= monthEnd)
            {
                calendarItems.Add(CopyForCalendar(subscription, nextDate));
                nextDate = nextDate.AddDays(everyDays);
            }
        }

        return Task.FromResult<IReadOnlyList<SubscriptionItem>>(calendarItems
            .OrderBy(item => item.NextBillingDate)
            .ThenBy(item => item.Name)
            .ToList());
    }

    public Task<IReadOnlyList<TeamMemberProfile>> GetTeamMembersAsync()
    {
        EnsureSignedIn();

        if (CurrentSession!.Role != UserRole.Manager)
        {
            return Task.FromResult<IReadOnlyList<TeamMemberProfile>>([]);
        }

        return Task.FromResult<IReadOnlyList<TeamMemberProfile>>(_store.TeamMembers
            .OrderBy(member => member.Email)
            .ToList());
    }

    public async Task<IReadOnlyList<SubscriptionItem>> GetManagedSubscriptionsAsync()
    {
        EnsureSignedIn();
        await RefreshManagedSubscriptionsAsync();

        if (CurrentSession!.Role != UserRole.Manager)
        {
            return [];
        }

        return _managedSubscriptions
            .OrderBy(item => item.OwnerEmail)
            .ThenBy(item => item.Name)
            .ToList();
    }

    public async Task UpsertSubscriptionAsync(SubscriptionItem subscription)
    {
        EnsureSignedIn();
        FillSubscriptionDefaults(subscription);

        var existing = _store.Subscriptions.FirstOrDefault(item => item.Id == subscription.Id);
        if (existing is null)
        {
            _store.Subscriptions.Add(subscription);
        }
        else
        {
            existing.Name = subscription.Name;
            existing.Category = subscription.Category;
            existing.MonthlyAmount = subscription.MonthlyAmount;
            existing.BillingFrequencyDays = subscription.BillingFrequencyDays;
            existing.NextBillingDate = subscription.NextBillingDate;
            existing.ReminderDaysBefore = subscription.ReminderDaysBefore;
            existing.OwnerUserId = subscription.OwnerUserId;
            existing.OwnerName = subscription.OwnerName;
            existing.OwnerEmail = subscription.OwnerEmail;
            existing.IsBusinessExpense = subscription.IsBusinessExpense;
            existing.Notes = subscription.Notes;
            existing.CurrencySymbol = subscription.CurrencySymbol;
        }

        await SaveStoreAsync();
    }

    public async Task DeleteSubscriptionAsync(string subscriptionId)
    {
        EnsureSignedIn();
        _store.Subscriptions.RemoveAll(item => item.Id == subscriptionId);
        await SaveStoreAsync();
    }

    public async Task UpsertTeamMemberAsync(TeamMemberProfile member, string? previousMemberId = null)
    {
        EnsureSignedIn();

        if (CurrentSession!.Role != UserRole.Manager || string.IsNullOrWhiteSpace(member.Email))
        {
            return;
        }

        var email = NormalizeEmail(member.Email);
        var oldId = string.IsNullOrWhiteSpace(previousMemberId) ? null : NormalizeEmail(previousMemberId);

        var duplicateExists = _store.TeamMembers.Any(existing =>
            NormalizeEmail(existing.Id) == email &&
            NormalizeEmail(existing.Id) != oldId);

        if (duplicateExists)
        {
            return;
        }

        if (!string.IsNullOrWhiteSpace(oldId))
        {
            _store.TeamMembers.RemoveAll(existing => NormalizeEmail(existing.Id) == oldId);
        }

        _store.TeamMembers.RemoveAll(existing => NormalizeEmail(existing.Id) == email);
        _store.TeamMembers.Add(new TeamMemberProfile
        {
            Id = email,
            Email = email,
            Name = string.IsNullOrWhiteSpace(member.Name) ? email : member.Name.Trim()
        });

        await SaveStoreAsync();
        await RefreshManagedSubscriptionsAsync();
    }

    public async Task RemoveTeamMemberAsync(string teamMemberId)
    {
        EnsureSignedIn();

        if (CurrentSession!.Role != UserRole.Manager)
        {
            return;
        }

        _store.TeamMembers.RemoveAll(member => member.Id == teamMemberId);
        await SaveStoreAsync();
        await RefreshManagedSubscriptionsAsync();
    }

    public Task<AppSettings> GetSettingsAsync()
    {
        EnsureSignedIn();
        return Task.FromResult(_store.Settings);
    }

    public async Task SaveSettingsAsync(AppSettings settings)
    {
        EnsureSignedIn();

        _store.Settings = settings;
        ApplySettingsToSubscriptions();
        _themeService.ApplyTheme(settings.ThemePreference);

        await SaveStoreAsync();
    }

    private void SyncProfileWithSession(AuthSession session)
    {
        _store.Profile ??= new UserProfile();
        _store.Profile.UserId = session.UserId;
        _store.Profile.Email = string.IsNullOrWhiteSpace(_store.Profile.Email)
            ? NormalizeEmail(session.Email)
            : NormalizeEmail(_store.Profile.Email);
        _store.Profile.DisplayName = string.IsNullOrWhiteSpace(_store.Profile.DisplayName)
            ? session.DisplayName
            : _store.Profile.DisplayName;
        _store.Profile.Role = _store.Profile.Role == default ? session.Role : _store.Profile.Role;

        session.Role = _store.Profile.Role;
    }

    private void EnsureStoreDefaults()
    {
        _store.Settings ??= new AppSettings();
        _store.Subscriptions ??= [];
        _store.TeamMembers ??= [];

        if (_store.UpdatedUtc == default)
        {
            _store.UpdatedUtc = DateTime.UtcNow;
        }
    }

    private void ApplySettingsToSubscriptions()
    {
        foreach (var subscription in _store.Subscriptions)
        {
            subscription.CurrencySymbol = _store.Settings.CurrencySymbol;
            subscription.ReminderDaysBefore = _store.Settings.ReminderDaysBefore;
            subscription.BillingFrequencyDays = NormalizeFrequency(subscription.BillingFrequencyDays);

            if (string.IsNullOrWhiteSpace(subscription.OwnerName))
            {
                subscription.OwnerName = subscription.OwnerEmail;
            }
        }
    }

    private List<SubscriptionItem> GetOwnSubscriptions()
    {
        ApplySettingsToSubscriptions();

        return _store.Subscriptions
            .Where(item => item.OwnerUserId == CurrentSession!.UserId || IsCurrentUserEmail(item.OwnerEmail))
            .OrderBy(item => item.NextBillingDate)
            .ToList();
    }

    private List<SubscriptionItem> GetVisibleSubscriptions(List<SubscriptionItem> ownSubscriptions)
    {
        return CurrentSession!.Role == UserRole.Manager
            ? _managedSubscriptions
            : ownSubscriptions;
    }

    private List<ReminderItem> BuildReminders(IEnumerable<SubscriptionItem> subscriptions)
    {
        var today = DateTime.Today;
        var reminders = new List<ReminderItem>();

        foreach (var subscription in subscriptions)
        {
            var reminderDate = subscription.NextBillingDate.AddDays(-_store.Settings.ReminderDaysBefore);
            if (today < reminderDate || today > subscription.NextBillingDate)
            {
                continue;
            }

            reminders.Add(new ReminderItem
            {
                Title = subscription.Name,
                Detail = $"{subscription.OwnerName} | {subscription.Category} | due {subscription.NextBillingDate:MMM dd}",
                ReminderDate = reminderDate,
                Amount = subscription.MonthlyAmount,
                CurrencySymbol = _store.Settings.CurrencySymbol
            });
        }

        return reminders
            .OrderBy(item => item.ReminderDate)
            .ThenBy(item => item.Title)
            .ToList();
    }

    private List<TeamSpendSummary> BuildTeamSummaries(IEnumerable<SubscriptionItem> subscriptions)
    {
        return subscriptions
            .GroupBy(item => item.OwnerEmail)
            .Select(group => new TeamSpendSummary
            {
                OwnerName = group.First().OwnerName,
                SubscriptionCount = group.Count(),
                MonthlyTotal = group.Sum(item => item.MonthlyEquivalent),
                CurrencySymbol = _store.Settings.CurrencySymbol
            })
            .OrderByDescending(item => item.MonthlyTotal)
            .ToList();
    }

    private async Task RefreshManagedSubscriptionsAsync()
    {
        _managedSubscriptions = [];

        if (CurrentSession?.Role != UserRole.Manager)
        {
            return;
        }

        var stores = await _firebaseSync.PullAllAsync(CurrentSession);
        var allowedEmails = _store.TeamMembers
            .Select(member => NormalizeEmail(member.Email))
            .Append(NormalizeEmail(CurrentSession.Email))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (var store in stores.Values)
        {
            if (store?.Profile is null)
            {
                continue;
            }

            var profileEmail = NormalizeEmail(store.Profile.Email);
            if (!allowedEmails.Contains(profileEmail))
            {
                continue;
            }

            store.Subscriptions ??= [];

            foreach (var subscription in store.Subscriptions)
            {
                subscription.OwnerEmail = string.IsNullOrWhiteSpace(subscription.OwnerEmail)
                    ? profileEmail
                    : NormalizeEmail(subscription.OwnerEmail);
                subscription.OwnerName = string.IsNullOrWhiteSpace(subscription.OwnerName)
                    ? store.Profile.DisplayName
                    : subscription.OwnerName;
                subscription.CurrencySymbol = _store.Settings.CurrencySymbol;
                subscription.BillingFrequencyDays = NormalizeFrequency(subscription.BillingFrequencyDays);
                _managedSubscriptions.Add(subscription);
            }

            var teamMember = _store.TeamMembers.FirstOrDefault(member =>
                NormalizeEmail(member.Email) == profileEmail);

            if (teamMember is not null && !string.IsNullOrWhiteSpace(store.Profile.DisplayName))
            {
                teamMember.Name = store.Profile.DisplayName;
            }
        }
    }

    private void FillSubscriptionDefaults(SubscriptionItem subscription)
    {
        subscription.Id = string.IsNullOrWhiteSpace(subscription.Id)
            ? Guid.NewGuid().ToString("N")
            : subscription.Id;
        subscription.OwnerUserId = CurrentSession!.UserId;
        subscription.OwnerName = CurrentSession.DisplayName;
        subscription.OwnerEmail = NormalizeEmail(CurrentSession.Email);
        subscription.ReminderDaysBefore = _store.Settings.ReminderDaysBefore;
        subscription.BillingFrequencyDays = NormalizeFrequency(subscription.BillingFrequencyDays);
        subscription.CurrencySymbol = _store.Settings.CurrencySymbol;
    }

    private async Task SaveStoreAsync()
    {
        _store.Profile = CreateProfile(CurrentSession!);
        _store.UpdatedUtc = DateTime.UtcNow;
        await _firebaseSync.PushAsync(CurrentSession!, _store);
    }

    private static SubscriptionItem CopyForCalendar(SubscriptionItem source, DateTime nextBillingDate)
    {
        return new SubscriptionItem
        {
            Id = source.Id,
            Name = source.Name,
            Category = source.Category,
            MonthlyAmount = source.MonthlyAmount,
            BillingFrequencyDays = source.BillingFrequencyDays,
            NextBillingDate = nextBillingDate,
            ReminderDaysBefore = source.ReminderDaysBefore,
            OwnerUserId = source.OwnerUserId,
            OwnerName = source.OwnerName,
            OwnerEmail = source.OwnerEmail,
            IsBusinessExpense = source.IsBusinessExpense,
            Notes = source.Notes,
            CurrencySymbol = source.CurrencySymbol
        };
    }

    private static TrackerDataStore CreateStore(AuthSession session)
    {
        return new TrackerDataStore
        {
            Profile = CreateProfile(session),
            Settings = new AppSettings(),
            Subscriptions = [],
            TeamMembers = [],
            UpdatedUtc = DateTime.UtcNow
        };
    }

    private static UserProfile CreateProfile(AuthSession session)
    {
        return new UserProfile
        {
            UserId = session.UserId,
            DisplayName = session.DisplayName,
            Email = NormalizeEmail(session.Email),
            Role = session.Role
        };
    }

    private bool IsCurrentUserEmail(string email)
    {
        return NormalizeEmail(email) == NormalizeEmail(CurrentSession?.Email ?? string.Empty);
    }

    private static string NormalizeEmail(string email)
    {
        return email.Trim().ToLowerInvariant();
    }

    private static int NormalizeFrequency(int value)
    {
        return value is 7 or 14 or 30 ? value : 30;
    }

    private void EnsureSignedIn()
    {
        if (CurrentSession is null)
        {
            throw new InvalidOperationException("You need to sign in first.");
        }
    }
}
