using Google.Apis.Auth;
using Microsoft.Extensions.Options;

namespace ThulirPark.Api.Auth;

public sealed record ExternalIdentity(string Provider, string Subject, string Email, string Name, string? PictureUrl);

public interface IGoogleTokenValidator
{
    /// <summary>Returns the identity in a Google ID token, or null if the token is not valid for our client ids.</summary>
    Task<ExternalIdentity?> ValidateAsync(string idToken, CancellationToken ct);
}

/// <summary>Checks the Google ID token's signature, expiry, issuer and audience against Google's public keys.</summary>
public sealed class GoogleTokenValidator(IOptions<GoogleAuthOptions> options, ILogger<GoogleTokenValidator> log) : IGoogleTokenValidator
{
    public async Task<ExternalIdentity?> ValidateAsync(string idToken, CancellationToken ct)
    {
        var clientIds = options.Value.ClientIds.Where(id => !string.IsNullOrWhiteSpace(id)).ToArray();
        if (clientIds.Length == 0)
        {
            log.LogError("Authentication:Google:ClientIds is empty, so Google sign-in cannot work.");
            return null;
        }
        try
        {
            var payload = await GoogleJsonWebSignature.ValidateAsync(idToken,
                new GoogleJsonWebSignature.ValidationSettings { Audience = clientIds });
            if (!payload.EmailVerified) return null;
            return new ExternalIdentity("google", payload.Subject, payload.Email, payload.Name ?? payload.Email, payload.Picture);
        }
        catch (InvalidJwtException e)
        {
            log.LogWarning("Rejected Google token: {Reason}", e.Message);
            return null;
        }
    }
}
