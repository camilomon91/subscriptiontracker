namespace SubscriptionManager.Models;

public sealed class TrackerDataStore
{
    public UserProfile Profile { get; set; } = new();
    public AppSettings Settings { get; set; } = new();
    public List<SubscriptionItem> Subscriptions { get; set; } = [];
    public List<TeamMemberProfile> TeamMembers { get; set; } = [];
    public DateTime UpdatedUtc { get; set; } = DateTime.UtcNow;
}
