namespace SubscriptionManager.Models;

public enum ThemePreference
{
    System,
    Light,
    Dark
}

public sealed class AppSettings
{
    public int ReminderDaysBefore { get; set; } = 3;
    public string CurrencySymbol { get; set; } = "$";
    public ThemePreference ThemePreference { get; set; } = ThemePreference.Light;
}
