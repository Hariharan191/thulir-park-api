using Microsoft.Extensions.Options;
using ThulirPark.Api.Domain;
using ThulirPark.Api.Storage;

namespace ThulirPark.Api.Auth;

/// <summary>Turns a verified external identity into our user, records the login, and issues a JWT.</summary>
public sealed class AuthService(
    IUserRepository users,
    ILoginRecordRepository logins,
    JwtTokenService tokens,
    IOptions<AdminOptions> admin,
    TimeProvider clock)
{
    public async Task<(AppUser User, IssuedToken Token)> SignInAsync(ExternalIdentity identity, HttpContext http, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        var isAdmin = admin.Value.Emails.Contains(identity.Email, StringComparer.OrdinalIgnoreCase);

        var user = await users.GetByProviderAsync(identity.Provider, identity.Subject, ct)
                   ?? new AppUser
                   {
                       Email = identity.Email,
                       Provider = identity.Provider,
                       ProviderUserId = identity.Subject,
                       CreatedAt = now,
                   };
        user.Name = identity.Name;
        user.PictureUrl = identity.PictureUrl;
        user.LastLoginAt = now;
        user.LoginCount++;
        user.Role = isAdmin ? Roles.Admin : Roles.Player;
        await users.UpsertAsync(user, ct);

        await logins.AddAsync(Record(http, identity.Email, identity.Provider, user.Id, success: true, reason: null), ct);
        return (user, tokens.Issue(user));
    }

    public Task RecordFailureAsync(HttpContext http, string provider, string reason, CancellationToken ct) =>
        logins.AddAsync(Record(http, "", provider, null, success: false, reason), ct);

    private LoginRecord Record(HttpContext http, string email, string provider, string? userId, bool success, string? reason) => new()
    {
        Email = email,
        Provider = provider,
        UserId = userId,
        Success = success,
        FailureReason = reason,
        IpAddress = http.Connection.RemoteIpAddress?.ToString(),
        UserAgent = Truncate(http.Request.Headers.UserAgent.ToString(), 256),
        LoggedInAt = clock.GetUtcNow(),
    };

    private static string? Truncate(string value, int max) =>
        string.IsNullOrEmpty(value) ? null : value.Length <= max ? value : value[..max];
}
