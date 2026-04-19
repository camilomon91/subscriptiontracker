using System.Collections.ObjectModel;
using System.Windows.Input;
using SubscriptionManager.Models;
using SubscriptionManager.Services;

namespace SubscriptionManager.ViewModels;

public sealed class TeamViewModel : BaseViewModel
{
    private readonly ITrackerService _trackerService;
    private string _memberEmail = string.Empty;
    private TeamMemberProfile? _selectedMember;
    private string _managerHint = string.Empty;
    private string? _editingMemberId;

    public TeamViewModel(ITrackerService trackerService)
    {
        _trackerService = trackerService;
        TeamMembers = new ObservableCollection<TeamMemberProfile>();
        TeamSpending = new ObservableCollection<TeamSpendSummary>();
        ManagedSubscriptions = new ObservableCollection<SubscriptionItem>();
        SaveMemberCommand = new Command(async () => await SaveMemberAsync());
        ModifyMemberCommand = new Command<TeamMemberProfile>(ModifyMember);
        DeleteMemberCommand = new Command<TeamMemberProfile>(async member => await DeleteMemberAsync(member));
        ClearMemberFormCommand = new Command(ClearMemberForm);
    }

    public ObservableCollection<TeamMemberProfile> TeamMembers { get; }

    public ObservableCollection<TeamSpendSummary> TeamSpending { get; }

    public ObservableCollection<SubscriptionItem> ManagedSubscriptions { get; }

    public ICommand SaveMemberCommand { get; }

    public ICommand ModifyMemberCommand { get; }

    public ICommand DeleteMemberCommand { get; }

    public ICommand ClearMemberFormCommand { get; }

    public string MemberEmail
    {
        get => _memberEmail;
        set => SetProperty(ref _memberEmail, value);
    }

    public TeamMemberProfile? SelectedMember
    {
        get => _selectedMember;
        set
        {
            if (SetProperty(ref _selectedMember, value) && value is not null)
            {
                _editingMemberId = value.Id;
                MemberEmail = value.Email;
                OnPropertyChanged(nameof(SaveMemberButtonText));
            }
        }
    }

    public string ManagerHint
    {
        get => _managerHint;
        set => SetProperty(ref _managerHint, value);
    }

    public bool IsManager => _trackerService.CurrentSession?.Role == UserRole.Manager;

    public string SaveMemberButtonText => string.IsNullOrWhiteSpace(_editingMemberId) ? "Add owner" : "Update owner";

    public async Task LoadAsync()
    {
        OnPropertyChanged(nameof(IsManager));
        ManagerHint = IsManager
            ? "Add people by email and keep an eye on shared spending."
            : "Team tools are only available to manager accounts.";

        ReplaceCollection(TeamMembers, await _trackerService.GetTeamMembersAsync());
        ReplaceCollection(TeamSpending, (await _trackerService.GetDashboardAsync()).TeamSummaries);
        ReplaceCollection(ManagedSubscriptions, await _trackerService.GetManagedSubscriptionsAsync());
    }

    private async Task SaveMemberAsync()
    {
        if (!IsManager)
        {
            StatusMessage = "Only managers can edit the team.";
            return;
        }

        if (string.IsNullOrWhiteSpace(MemberEmail))
        {
            StatusMessage = "Enter an email address.";
            return;
        }

        var member = new TeamMemberProfile
        {
            Id = string.IsNullOrWhiteSpace(_editingMemberId) ? MemberEmail.Trim().ToLowerInvariant() : _editingMemberId,
            Email = MemberEmail.Trim(),
            Name = MemberEmail.Trim()
        };

        await _trackerService.UpsertTeamMemberAsync(member, _editingMemberId);
        StatusMessage = string.IsNullOrWhiteSpace(_editingMemberId)
            ? "Team member added."
            : "Team member updated.";
        ClearMemberForm();
        await LoadAsync();
    }

    private async Task DeleteMemberAsync(TeamMemberProfile? member)
    {
        if (member is null)
        {
            return;
        }

        await _trackerService.RemoveTeamMemberAsync(member.Id);
        StatusMessage = $"{member.Email} removed.";
        if (_editingMemberId == member.Id)
        {
            ClearMemberForm();
        }

        await LoadAsync();
    }

    private void ModifyMember(TeamMemberProfile? member)
    {
        if (member is null)
        {
            return;
        }

        SelectedMember = member;
        StatusMessage = $"Editing {member.Email}";
    }

    private void ClearMemberForm()
    {
        _editingMemberId = null;
        SelectedMember = null;
        MemberEmail = string.Empty;
        OnPropertyChanged(nameof(SaveMemberButtonText));
    }
}
