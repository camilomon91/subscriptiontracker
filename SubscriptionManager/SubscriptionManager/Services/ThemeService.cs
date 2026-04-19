using SubscriptionManager.Models;

namespace SubscriptionManager.Services;

public interface IThemeService
{
    void ApplyTheme(ThemePreference preference);
}

public sealed class ThemeService : IThemeService
{
    public void ApplyTheme(ThemePreference preference)
    {
        if (Application.Current is null)
        {
            return;
        }

        Application.Current.UserAppTheme = preference switch
        {
            ThemePreference.Light => AppTheme.Light,
            ThemePreference.Dark => AppTheme.Dark,
            _ => AppTheme.Unspecified
        };
    }
}
