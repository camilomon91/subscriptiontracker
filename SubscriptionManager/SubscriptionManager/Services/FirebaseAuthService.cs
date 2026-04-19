using System.Net.Http.Json;
using System.Text.Json;
using SubscriptionManager.Models;

namespace SubscriptionManager.Services;

public interface IFirebaseAuthService
{
    Task<AuthResult> SignInAsync(string email, string password, CancellationToken cancellationToken = default);
    Task<AuthResult> SignUpAsync(string email, string password, UserRole role, CancellationToken cancellationToken = default);
    Task<AuthResult> SendPasswordResetAsync(string email, CancellationToken cancellationToken = default);
    Task<AuthResult> ChangePasswordAsync(AuthSession session, string newPassword, CancellationToken cancellationToken = default);
}

public sealed class FirebaseAuthService : IFirebaseAuthService
{
    private readonly HttpClient _httpClient = new();
    private FirebaseOptions? _options;

    public Task<AuthResult> SignInAsync(string email, string password, CancellationToken cancellationToken = default)
    {
        return RunAuthAsync("signInWithPassword", email, password, null, cancellationToken);
    }

    public Task<AuthResult> SignUpAsync(string email, string password, UserRole role, CancellationToken cancellationToken = default)
    {
        return RunAuthAsync("signUp", email, password, role, cancellationToken);
    }

    public async Task<AuthResult> SendPasswordResetAsync(string email, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return new AuthResult { Message = "Enter your email first." };
        }

        var options = await GetOptionsAsync();
        if (string.IsNullOrWhiteSpace(options.ApiKey))
        {
            return new AuthResult { Message = "Firebase settings are missing." };
        }

        var endpoint = $"https://identitytoolkit.googleapis.com/v1/accounts:sendOobCode?key={options.ApiKey}";
        var response = await _httpClient.PostAsJsonAsync(endpoint, new
        {
            requestType = "PASSWORD_RESET",
            email
        }, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var message = await response.Content.ReadAsStringAsync(cancellationToken);
            return new AuthResult { Message = $"Password reset failed: {message}" };
        }

        return new AuthResult
        {
            IsSuccess = true,
            Message = "Password reset email sent."
        };
    }

    public async Task<AuthResult> ChangePasswordAsync(AuthSession session, string newPassword, CancellationToken cancellationToken = default)
    {
        if (session is null || string.IsNullOrWhiteSpace(session.IdToken))
        {
            return new AuthResult { Message = "Sign in again first." };
        }

        if (string.IsNullOrWhiteSpace(newPassword))
        {
            return new AuthResult { Message = "Enter a new password." };
        }

        var options = await GetOptionsAsync();
        if (string.IsNullOrWhiteSpace(options.ApiKey))
        {
            return new AuthResult { Message = "Firebase settings are missing." };
        }

        var endpoint = $"https://identitytoolkit.googleapis.com/v1/accounts:update?key={options.ApiKey}";
        var response = await _httpClient.PostAsJsonAsync(endpoint, new
        {
            idToken = session.IdToken,
            password = newPassword,
            returnSecureToken = true
        }, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var message = await response.Content.ReadAsStringAsync(cancellationToken);
            return new AuthResult { Message = $"Could not change password: {message}" };
        }

        return new AuthResult
        {
            IsSuccess = true,
            Message = "Password changed."
        };
    }

    private async Task<AuthResult> RunAuthAsync(string action, string email, string password, UserRole? role, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            return new AuthResult { Message = "Enter email and password." };
        }

        var options = await GetOptionsAsync();
        if (string.IsNullOrWhiteSpace(options.ApiKey))
        {
            return new AuthResult { Message = "Firebase settings are missing." };
        }

        var endpoint = $"https://identitytoolkit.googleapis.com/v1/accounts:{action}?key={options.ApiKey}";
        var response = await _httpClient.PostAsJsonAsync(endpoint, new
        {
            email,
            password,
            returnSecureToken = true
        }, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var message = await response.Content.ReadAsStringAsync(cancellationToken);
            return new AuthResult { Message = $"Firebase auth failed: {message}" };
        }

        var json = await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: cancellationToken);
        var displayName = email.Contains('@', StringComparison.Ordinal)
            ? email.Split('@')[0]
            : email;

        return new AuthResult
        {
            IsSuccess = true,
            Message = action == "signUp" ? "Account created." : "Signed in.",
            Session = new AuthSession
            {
                UserId = ReadValue(json, "localId"),
                DisplayName = ReadValue(json, "displayName", displayName),
                Email = ReadValue(json, "email", email),
                IdToken = ReadValue(json, "idToken"),
                Role = role ?? UserRole.Owner
            }
        };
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

    private static string ReadValue(JsonElement json, string name, string fallback = "")
    {
        if (json.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String)
        {
            return value.GetString() ?? fallback;
        }

        return fallback;
    }
}
