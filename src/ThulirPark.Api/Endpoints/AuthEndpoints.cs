using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.Options;
using ThulirPark.Api.Auth;
using ThulirPark.Api.Storage;

namespace ThulirPark.Api.Endpoints;

public static class AuthEndpoints
{
    public static RouteGroupBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/auth").WithTags("Auth");

        group.MapPost("/google", async Task<Results<Ok<LoginResponse>, UnauthorizedHttpResult, ValidationProblem>> (
            GoogleLoginRequest req, IGoogleTokenValidator google, AuthService auth, HttpContext http, CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(req.IdToken))
                return TypedResults.ValidationProblem(new Dictionary<string, string[]> { ["idToken"] = ["idToken is required."] });

            var identity = await google.ValidateAsync(req.IdToken, ct);
            if (identity is null)
            {
                await auth.RecordFailureAsync(http, "google", "Invalid Google token", ct);
                return TypedResults.Unauthorized();
            }
            var (user, token) = await auth.SignInAsync(identity, http, ct);
            return TypedResults.Ok(new LoginResponse(token.AccessToken, token.ExpiresAt, UserDto.From(user)));
        })
        .RequireRateLimiting("auth")
        .WithSummary("Exchange a Google ID token for an API JWT")
        .WithDescription("Send the `credential` from Google Identity Services (web) or the idToken from native Google sign-in (Android).");

        group.MapPost("/dev", async Task<Results<Ok<LoginResponse>, NotFound, ValidationProblem>> (
            DevLoginRequest req, IOptions<DevLoginOptions> dev, IWebHostEnvironment env, AuthService auth, HttpContext http, CancellationToken ct) =>
        {
            if (!dev.Value.Enabled || !env.IsDevelopment()) return TypedResults.NotFound();
            if (string.IsNullOrWhiteSpace(req.Name) || string.IsNullOrWhiteSpace(req.Email) || !req.Email.Contains('@'))
                return TypedResults.ValidationProblem(new Dictionary<string, string[]> { ["email"] = ["Name and a valid email are required."] });

            var email = req.Email.Trim().ToLowerInvariant();
            var (user, token) = await auth.SignInAsync(new ExternalIdentity("dev", email, email, req.Name.Trim(), null), http, ct);
            return TypedResults.Ok(new LoginResponse(token.AccessToken, token.ExpiresAt, UserDto.From(user)));
        })
        .RequireRateLimiting("auth")
        .WithSummary("Development-only sign-in without Google")
        .WithDescription("Returns 404 unless DevLogin:Enabled is true and the environment is Development.");

        group.MapGet("/me", async Task<Results<Ok<UserDto>, UnauthorizedHttpResult>> (
            ClaimsPrincipal principal, IUserRepository users, CancellationToken ct) =>
        {
            var user = await users.GetByIdAsync(principal.UserId(), ct);
            return user is null ? TypedResults.Unauthorized() : TypedResults.Ok(UserDto.From(user));
        })
        .RequireAuthorization()
        .WithSummary("The signed-in user");

        return group;
    }

    public static string UserId(this ClaimsPrincipal principal) =>
        principal.FindFirstValue("sub") ?? "";
}
