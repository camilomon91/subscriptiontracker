using SubscriptionManager.Services;
using SubscriptionManager.ViewModels;

namespace SubscriptionManager.Pages;

public partial class SubscriptionsPage : ContentPage
{
    private readonly SubscriptionsViewModel _viewModel;

    public SubscriptionsPage()
    {
        InitializeComponent();
        _viewModel = ServiceHelper.GetService<SubscriptionsViewModel>();
        BindingContext = _viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.LoadAsync();
    }
}
