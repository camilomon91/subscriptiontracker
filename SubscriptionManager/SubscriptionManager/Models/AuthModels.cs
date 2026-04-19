using System.Text.Json.Serialization;

namespace SubscriptionManager.Models;

public sealed class AuthSession
{
    public string UserId { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string IdToken { get; set; } = string.Empty;
    public UserRole Role { get; set; } = UserRole.Owner;
}

public sealed class AuthResult
{
    public bool IsSuccess { get; init; }
    public string Message { get; init; } = string.Empty;
    public AuthSession? Session { get; init; }
}

public sealed class FirebaseOptions
{
    [JsonPropertyName("apiKey")]
    public string ApiKey { get; set; } = string.Empty;

    [JsonPropertyName("databaseUrl")]
    public string DatabaseUrl { get; set; } = string.Empty;
}
