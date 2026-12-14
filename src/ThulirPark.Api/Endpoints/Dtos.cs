using ThulirPark.Api.Domain;

namespace ThulirPark.Api.Endpoints;

public sealed record GoogleLoginRequest(string IdToken);
public sealed record DevLoginRequest(string Name, string Email);
public sealed record UserDto(string Id, string Name, string Email, string? PictureUrl, string Role)
{
    public static UserDto From(AppUser u) => new(u.Id, u.Name, u.Email, u.PictureUrl, u.Role);
}
public sealed record LoginResponse(string AccessToken, DateTimeOffset ExpiresAt, UserDto User);

public sealed record SubmitScoreRequest(string GameId, int Score, int DurationSeconds);
public sealed record ScoreDto(string Id, string GameId, int Score, int MaxScore, int DurationSeconds, DateTimeOffset PlayedAt)
{
    public static ScoreDto From(ScoreEntry s) => new(s.Id, s.GameId, s.Score, s.MaxScore, s.DurationSeconds, s.PlayedAt);
}
public sealed record AdminUserDto(string Id, string Name, string Email, string Provider, string Role, DateTimeOffset CreatedAt, DateTimeOffset LastLoginAt, int LoginCount)
{
    public static AdminUserDto From(AppUser u) => new(u.Id, u.Name, u.Email, u.Provider, u.Role, u.CreatedAt, u.LastLoginAt, u.LoginCount);
}
