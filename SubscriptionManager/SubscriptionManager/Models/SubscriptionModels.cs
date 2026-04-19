using System.Text.Json.Serialization;

namespace SubscriptionManager.Models;

public enum SubscriptionCategory
{
    Streaming,
    Software,
    Fitness,
    Utilities,
    Productivity,
    Business,
    Education,
    Other
}

public sealed class SubscriptionItem
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = string.Empty;
    public SubscriptionCategory Category { get; set; } = SubscriptionCategory.Other;
    public decimal MonthlyAmount { get; set; }
    [JsonPropertyName("BillingFrequencyMonths")]
    public int BillingFrequencyDays { get; set; } = 30;
    public DateTime NextBillingDate { get; set; } = DateTime.Today.AddDays(7);
    public int ReminderDaysBefore { get; set; } = 3;
    public string OwnerUserId { get; set; } = string.Empty;
    public string OwnerName { get; set; } = string.Empty;
    public string OwnerEmail { get; set; } = string.Empty;
    public bool IsBusinessExpense { get; set; }
    public string Notes { get; set; } = string.Empty;

    [JsonIgnore]
    public string CurrencySymbol { get; set; } = "$";

    [JsonIgnore]
    public decimal MonthlyEquivalent => BillingFrequencyDays <= 0 ? MonthlyAmount : MonthlyAmount * (30m / BillingFrequencyDays);

    [JsonIgnore]
    public string AmountText => $"{CurrencySymbol}{MonthlyAmount:0.00}";

    [JsonIgnore]
    public string MonthlyEquivalentText => $"{CurrencySymbol}{MonthlyEquivalent:0.00}/mo";

    [JsonIgnore]
    public string NextBillingText => NextBillingDate.ToString("MMM dd");

    [JsonIgnore]
    public string ReminderText => $"Remind {ReminderDaysBefore} day(s) before";

    [JsonIgnore]
    public string FrequencyText => $"Every {BillingFrequencyDays} days";
}

public sealed class TeamMemberProfile
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
}

public sealed class UserProfile
{
    public string UserId { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public UserRole Role { get; set; } = UserRole.Owner;
}

public sealed class ReminderItem
{
    public string Title { get; set; } = string.Empty;
    public string Detail { get; set; } = string.Empty;
    public DateTime ReminderDate { get; set; }
    public decimal Amount { get; set; }
    public string CurrencySymbol { get; set; } = "$";

    [JsonIgnore]
    public string AmountText => $"{CurrencySymbol}{Amount:0.00}";

    [JsonIgnore]
    public string ReminderDateText => ReminderDate.ToString("ddd, MMM dd");
}

public sealed class TeamSpendSummary
{
    public string OwnerName { get; set; } = string.Empty;
    public int SubscriptionCount { get; set; }
    public decimal MonthlyTotal { get; set; }
    public string CurrencySymbol { get; set; } = "$";

    [JsonIgnore]
    public string MonthlyTotalText => $"{CurrencySymbol}{MonthlyTotal:0.00}/mo";
}

public sealed class DashboardSnapshot
{
    public decimal MonthlyTotal { get; set; }
    public decimal TeamMonthlyTotal { get; set; }
    public int ActiveSubscriptionCount { get; set; }
    public int UpcomingChargeCount { get; set; }
    public string CurrencySymbol { get; set; } = "$";
    public List<ReminderItem> UpcomingCharges { get; set; } = [];
    public List<TeamSpendSummary> TeamSummaries { get; set; } = [];

    [JsonIgnore]
    public string MonthlyTotalText => $"{CurrencySymbol}{MonthlyTotal:0.00}";

    [JsonIgnore]
    public string TeamMonthlyTotalText => $"{CurrencySymbol}{TeamMonthlyTotal:0.00}";
}
