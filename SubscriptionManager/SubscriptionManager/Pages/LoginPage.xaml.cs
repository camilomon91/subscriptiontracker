using SubscriptionManager.Models;
using SubscriptionManager.Services;
using SubscriptionManager.ViewModels;

namespace SubscriptionManager.Pages;

public partial class LoginPage : ContentPage
{
    private readonly LoginViewModel _viewModel;

    public LoginPage()
    {
        InitializeComponent();
        _viewModel = ServiceHelper.GetService<LoginViewModel>();
        _viewModel.SignedIn += OnSignedIn;
        BindingContext = _viewModel;
    }

    private async void OnSignedIn(object? sender, AuthSession session)
    {
        if (Application.Current is App app)
        {
            await app.SignInAsync(session);
        }
    }
}
