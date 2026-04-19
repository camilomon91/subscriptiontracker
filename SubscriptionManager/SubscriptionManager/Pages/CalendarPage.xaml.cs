using SubscriptionManager.Services;
using SubscriptionManager.ViewModels;

namespace SubscriptionManager.Pages;

public partial class CalendarPage : ContentPage
{
    private readonly CalendarViewModel _viewModel;

    public CalendarPage()
    {
        InitializeComponent();
        _viewModel = ServiceHelper.GetService<CalendarViewModel>();
        BindingContext = _viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.LoadAsync();
    }
}
