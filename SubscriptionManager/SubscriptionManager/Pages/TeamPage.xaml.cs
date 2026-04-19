using SubscriptionManager.Services;
using SubscriptionManager.ViewModels;
using SubscriptionManager.Models;

namespace SubscriptionManager.Pages;

public partial class TeamPage : ContentPage
{
    private readonly TeamViewModel _viewModel;

    public TeamPage()
    {
        InitializeComponent();
        _viewModel = ServiceHelper.GetService<TeamViewModel>();
        BindingContext = _viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        var trackerService = ServiceHelper.GetService<ITrackerService>();
        if (trackerService.CurrentSession?.Role != UserRole.Manager)
        {
            await Shell.Current.GoToAsync("//dashboard");
            return;
        }

        await _viewModel.LoadAsync();
    }
}
