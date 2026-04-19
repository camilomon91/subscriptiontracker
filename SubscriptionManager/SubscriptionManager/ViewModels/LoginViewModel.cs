using System.Collections.ObjectModel;
using System.Windows.Input;
using SubscriptionManager.Models;
using SubscriptionManager.Services;

namespace SubscriptionManager.ViewModels;

public sealed class LoginViewModel : BaseViewModel
{
    private readonly IFirebaseAuthService _authService;
    private string _email = string.Empty;
    private string _password = string.Empty;
    private UserRole? _selectedSignUpRole;
    private bool _isSignUpMode;

    public LoginViewModel(IFirebaseAuthService authService)
    {
        _authService = authService;
        SignUpRoles = new ObservableCollection<UserRole>(Enum.GetValues<UserRole>());
        SubmitCommand = new Command(async () => await SubmitAsync());
        SwitchToSignInCommand = new Command(() => IsSignUpMode = false);
        SwitchToSignUpCommand = new Command(() => IsSignUpMode = true);
        ForgotPasswordCommand = new Command(async () => await ForgotPasswordAsync());
    }

    public event EventHandler<AuthSession>? SignedIn;

    public ObservableCollection<UserRole> SignUpRoles { get; }

    public ICommand SubmitCommand { get; }

    public ICommand SwitchToSignInCommand { get; }

    public ICommand SwitchToSignUpCommand { get; }

    public ICommand ForgotPasswordCommand { get; }

    public string Email
    {
        get => _email;
        set => SetProperty(ref _email, value);
    }

    public string Password
    {
        get => _password;
        set => SetProperty(ref _password, value);
    }

    public UserRole? SelectedSignUpRole
    {
        get => _selectedSignUpRole;
        set => SetProperty(ref _selectedSignUpRole, value);
    }

    public bool IsSignUpMode
    {
        get => _isSignUpMode;
        set
        {
            if (SetProperty(ref _isSignUpMode, value))
            {
                OnPropertyChanged(nameof(IsSignInMode));
                OnPropertyChanged(nameof(SubmitText));
                OnPropertyChanged(nameof(FormTitle));
            }
        }
    }

    public bool IsSignInMode => !IsSignUpMode;

    public string SubmitText => IsSignUpMode ? "Create account" : "Sign in";

    public string FormTitle => IsSignUpMode ? "Create account" : "Sign in";

    private async Task SubmitAsync()
    {
        if (IsSignUpMode)
        {
            if (SelectedSignUpRole is null)
            {
                StatusMessage = "Pick a role before you continue.";
                return;
            }

            await RunAuthAsync(() => _authService.SignUpAsync(Email, Password, SelectedSignUpRole.Value), "Creating account...");
            return;
        }

        await RunAuthAsync(() => _authService.SignInAsync(Email, Password), "Signing in...");
    }

    private async Task ForgotPasswordAsync()
    {
        if (IsBusy)
        {
            return;
        }

        IsBusy = true;
        StatusMessage = "Sending reset email...";

        try
        {
            var result = await _authService.SendPasswordResetAsync(Email);
            StatusMessage = result.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task RunAuthAsync(Func<Task<AuthResult>> action, string busyMessage)
    {
        if (IsBusy)
        {
            return;
        }

        IsBusy = true;
        StatusMessage = busyMessage;

        try
        {
            var result = await action();
            StatusMessage = result.Message;
            if (result.IsSuccess && result.Session is not null)
            {
                SignedIn?.Invoke(this, result.Session);
            }
        }
        finally
        {
            IsBusy = false;
        }
    }
}
