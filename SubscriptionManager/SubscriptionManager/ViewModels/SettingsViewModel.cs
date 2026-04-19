using System.Collections.ObjectModel;
using System.Windows.Input;
using SubscriptionManager.Models;
using SubscriptionManager.Services;

namespace SubscriptionManager.ViewModels;

public sealed class SettingsViewModel : BaseViewModel
{
    private readonly ITrackerService _trackerService;
    private readonly IFirebaseAuthService _authService;
    private string _currencySymbol = string.Empty;
    private int _reminderDaysBefore;
    private ThemePreference _selectedThemePreference = ThemePreference.Light;
    private string _newPassword = string.Empty;
    private string _confirmPassword = string.Empty;

    public SettingsViewModel(ITrackerService trackerService, IFirebaseAuthService authService)
    {
        _trackerService = trackerService;
        _authService = authService;
        ThemeOptions = new ObservableCollection<ThemePreference>(
            Enum.GetValues<ThemePreference>().Where(option => option != ThemePreference.System));
        SaveCommand = new Command(async () => await SaveAsync());
        ChangePasswordCommand = new Command(async () => await ChangePasswordAsync());
        SignOutCommand = new Command(SignOut);
    }

    public ObservableCollection<ThemePreference> ThemeOptions { get; }

    public ICommand SaveCommand { get; }

    public ICommand ChangePasswordCommand { get; }

    public ICommand SignOutCommand { get; }

    public string CurrencySymbol
    {
        get => _currencySymbol;
        set => SetProperty(ref _currencySymbol, value);
    }

    public int ReminderDaysBefore
    {
        get => _reminderDaysBefore;
        set => SetProperty(ref _reminderDaysBefore, value);
    }

    public ThemePreference SelectedThemePreference
    {
        get => _selectedThemePreference;
        set => SetProperty(ref _selectedThemePreference, value);
    }

    public string NewPassword
    {
        get => _newPassword;
        set => SetProperty(ref _newPassword, value);
    }

    public string ConfirmPassword
    {
        get => _confirmPassword;
        set => SetProperty(ref _confirmPassword, value);
    }

    public async Task LoadAsync()
    {
        var settings = await _trackerService.GetSettingsAsync();
        CurrencySymbol = settings.CurrencySymbol;
        ReminderDaysBefore = settings.ReminderDaysBefore;
        SelectedThemePreference = settings.ThemePreference == ThemePreference.System
            ? ThemePreference.Light
            : settings.ThemePreference;
        StatusMessage = "Your settings are ready.";
    }

    private async Task SaveAsync()
    {
        await _trackerService.SaveSettingsAsync(new AppSettings
        {
            CurrencySymbol = string.IsNullOrWhiteSpace(CurrencySymbol) ? "$" : CurrencySymbol,
            ReminderDaysBefore = ReminderDaysBefore <= 0 ? 3 : ReminderDaysBefore,
            ThemePreference = SelectedThemePreference
        });

        StatusMessage = "Settings saved.";
    }

    private async Task ChangePasswordAsync()
    {
        if (string.IsNullOrWhiteSpace(NewPassword) || string.IsNullOrWhiteSpace(ConfirmPassword))
        {
            StatusMessage = "Enter and confirm a new password.";
            return;
        }

        if (!string.Equals(NewPassword, ConfirmPassword, StringComparison.Ordinal))
        {
            StatusMessage = "Passwords do not match.";
            return;
        }

        var session = _trackerService.CurrentSession;
        if (session is null)
        {
            StatusMessage = "Sign in again before changing password.";
            return;
        }

        var result = await _authService.ChangePasswordAsync(session, NewPassword);
        StatusMessage = result.Message;

        if (result.IsSuccess)
        {
            NewPassword = string.Empty;
            ConfirmPassword = string.Empty;
        }
    }

    private void SignOut()
    {
        if (Application.Current is App app)
        {
            app.SignOut();
        }
    }
}
