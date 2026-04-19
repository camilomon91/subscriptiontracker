using System.Text;
using System.Text.Json;
using SubscriptionManager.Models;

namespace SubscriptionManager.Services;

public interface IFirebaseSyncService
{
    Task<TrackerDataStore?> PullAsync(AuthSession session, CancellationToken cancellationToken = default);
    Task<IReadOnlyDictionary<string, TrackerDataStore>> PullAllAsync(AuthSession session, CancellationToken cancellationToken = default);
    Task PushAsync(AuthSession session, TrackerDataStore data, CancellationToken cancellationToken = default);
}

public sealed class FirebaseSyncService : IFirebaseSyncService
{
    private readonly HttpClient _httpClient = new();
    private FirebaseOptions? _options;

    public async Task<TrackerDataStore?> PullAsync(AuthSession session, CancellationToken cancellationToken = default)
    {
        var options = await GetOptionsAsync();
        if (string.IsNullOrWhiteSpace(options.DatabaseUrl) || string.IsNullOrWhiteSpace(session.IdToken))
        {
            return null;
        }

        var response = await _httpClient.GetAsync($"{options.DatabaseUrl.TrimEnd('/')}/users/{session.UserId}.json?auth={session.IdToken}", cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        return await JsonSerializer.DeserializeAsync<TrackerDataStore>(stream, cancellationToken: cancellationToken);
    }

    public async Task<IReadOnlyDictionary<string, TrackerDataStore>> PullAllAsync(AuthSession session, CancellationToken cancellationToken = default)
    {
        var options = await GetOptionsAsync();
        if (string.IsNullOrWhiteSpace(options.DatabaseUrl) || string.IsNullOrWhiteSpace(session.IdToken))
        {
            return new Dictionary<string, TrackerDataStore>();
        }

        var response = await _httpClient.GetAsync($"{options.DatabaseUrl.TrimEnd('/')}/users.json?auth={session.IdToken}", cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            return new Dictionary<string, TrackerDataStore>();
        }

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        return await JsonSerializer.DeserializeAsync<Dictionary<string, TrackerDataStore>>(stream, cancellationToken: cancellationToken)
            ?? new Dictionary<string, TrackerDataStore>();
    }

    public async Task PushAsync(AuthSession session, TrackerDataStore data, CancellationToken cancellationToken = default)
    {
        var options = await GetOptionsAsync();
        if (string.IsNullOrWhiteSpace(options.DatabaseUrl) || string.IsNullOrWhiteSpace(session.IdToken))
        {
            return;
        }

        data.UpdatedUtc = DateTime.UtcNow;
        var json = JsonSerializer.Serialize(data);
        using var content = new StringContent(json, Encoding.UTF8, "application/json");
        await _httpClient.PutAsync($"{options.DatabaseUrl.TrimEnd('/')}/users/{session.UserId}.json?auth={session.IdToken}", content, cancellationToken);
    }

    private async Task<FirebaseOptions> GetOptionsAsync()
    {
        if (_options is not null)
        {
            return _options;
        }

        try
        {
            await using var stream = await FileSystem.OpenAppPackageFileAsync("firebase.settings.json");
            _options = await JsonSerializer.DeserializeAsync<FirebaseOptions>(stream) ?? new FirebaseOptions();
        }
        catch
        {
            _options = new FirebaseOptions();
        }

        return _options;
    }
}
