using ThulirPark.Api.Domain;

namespace ThulirPark.Api.Storage.Excel;

/// <summary>The three worksheets in the workbook: Users, Logins and Scores.</summary>
public static class Sheets
{
    public static readonly SheetMap<AppUser> Users = new("Users",
    [
        new("Id", u => u.Id),
        new("Email", u => u.Email),
        new("Name", u => u.Name),
        new("PictureUrl", u => u.PictureUrl),
        new("Provider", u => u.Provider),
        new("ProviderUserId", u => u.ProviderUserId),
        new("Role", u => u.Role),
        new("CreatedAt", u => u.CreatedAt),
        new("LastLoginAt", u => u.LastLoginAt),
        new("LoginCount", u => u.LoginCount),
    ], r => new AppUser
    {
        Id = r.Text("Id"),
        Email = r.Text("Email"),
        Name = r.Text("Name"),
        PictureUrl = r.TextOrNull("PictureUrl"),
        Provider = r.Text("Provider"),
        ProviderUserId = r.Text("ProviderUserId"),
        Role = r.TextOrNull("Role") ?? Roles.Player,
        CreatedAt = r.Date("CreatedAt"),
        LastLoginAt = r.Date("LastLoginAt"),
        LoginCount = r.Int("LoginCount"),
    });

    public static readonly SheetMap<LoginRecord> Logins = new("Logins",
    [
        new("Id", l => l.Id),
        new("LoggedInAt", l => l.LoggedInAt),
        new("UserId", l => l.UserId),
        new("Email", l => l.Email),
        new("Provider", l => l.Provider),
        new("Success", l => l.Success),
        new("FailureReason", l => l.FailureReason),
        new("IpAddress", l => l.IpAddress),
        new("UserAgent", l => l.UserAgent),
    ], r => new LoginRecord
    {
        Id = r.Text("Id"),
        LoggedInAt = r.Date("LoggedInAt"),
        UserId = r.TextOrNull("UserId"),
        Email = r.Text("Email"),
        Provider = r.Text("Provider"),
        Success = r.Bool("Success"),
        FailureReason = r.TextOrNull("FailureReason"),
        IpAddress = r.TextOrNull("IpAddress"),
        UserAgent = r.TextOrNull("UserAgent"),
    });

    public static readonly SheetMap<ScoreEntry> Scores = new("Scores",
    [
        new("Id", s => s.Id),
        new("PlayedAt", s => s.PlayedAt),
        new("UserId", s => s.UserId),
        new("PlayerName", s => s.PlayerName),
        new("GameId", s => s.GameId),
        new("Score", s => s.Score),
        new("MaxScore", s => s.MaxScore),
        new("DurationSeconds", s => s.DurationSeconds),
    ], r => new ScoreEntry
    {
        Id = r.Text("Id"),
        PlayedAt = r.Date("PlayedAt"),
        UserId = r.Text("UserId"),
        PlayerName = r.Text("PlayerName"),
        GameId = r.Text("GameId"),
        Score = r.Int("Score"),
        MaxScore = r.Int("MaxScore"),
        DurationSeconds = r.Int("DurationSeconds"),
    });

    public static IEnumerable<ISheetMap> All => [Users, Logins, Scores];
}
