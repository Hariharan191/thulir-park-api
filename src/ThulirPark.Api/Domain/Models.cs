namespace ThulirPark.Api.Domain;

/// <summary>A player or parent account. Created on first Google sign-in.</summary>
public sealed record AppUser
{
    public string Id { get; init; } = Guid.NewGuid().ToString("N");
    public string Email { get; init; } = "";
    public string Name { get; set; } = "";
    public string? PictureUrl { get; set; }
    /// <summary>"google" or "dev" (local development only).</summary>
    public string Provider { get; init; } = "google";
    /// <summary>The subject id from the identity provider.</summary>
    public string ProviderUserId { get; init; } = "";
    public string Role { get; set; } = Roles.Player;
    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;
    public DateTimeOffset LastLoginAt { get; set; } = DateTimeOffset.UtcNow;
    public int LoginCount { get; set; }
}

public static class Roles
{
    public const string Player = "Player";
    public const string Admin = "Admin";
}

/// <summary>One row per sign-in attempt, kept for auditing.</summary>
public sealed record LoginRecord
{
    public string Id { get; init; } = Guid.NewGuid().ToString("N");
    public string? UserId { get; init; }
    public string Email { get; init; } = "";
    public string Provider { get; init; } = "";
    public bool Success { get; init; }
    public string? FailureReason { get; init; }
    public string? IpAddress { get; init; }
    public string? UserAgent { get; init; }
    public DateTimeOffset LoggedInAt { get; init; } = DateTimeOffset.UtcNow;
}

/// <summary>One finished game round.</summary>
public sealed record ScoreEntry
{
    public string Id { get; init; } = Guid.NewGuid().ToString("N");
    public string UserId { get; init; } = "";
    public string PlayerName { get; init; } = "";
    public string GameId { get; init; } = "";
    public int Score { get; init; }
    public int MaxScore { get; init; }
    public int DurationSeconds { get; init; }
    public DateTimeOffset PlayedAt { get; init; } = DateTimeOffset.UtcNow;
}

/// <summary>A game the API accepts scores for. Unknown game ids are rejected.</summary>
public sealed record GameInfo(string Id, string Title, string Description, string Emoji, int MinAge, int MaxAge, int MaxScore);

public static class GameCatalog
{
    public static readonly IReadOnlyList<GameInfo> All =
    [
        new("count-the-stars", "Count the Stars", "Count the twinkling stars and tap the right number.", "⭐", 3, 7, 100),
        new("colour-splash", "Colour Splash", "Tap the paint pot that matches the colour name.", "🎨", 3, 8, 100),
        new("memory-garden", "Memory Garden", "Flip the flower cards and find all the pairs.", "🌷", 4, 12, 100),
        new("quick-sums", "Quick Sums", "Solve as many sums as you can before the timer ends.", "➕", 6, 15, 300),
        new("word-builder", "Word Builder", "Put the letters in order to build the word.", "🔤", 6, 12, 100),
        new("pattern-train", "Pattern Train", "Find what comes next on the pattern train.", "🚂", 4, 10, 100),
    ];

    public static GameInfo? Find(string id) => All.FirstOrDefault(g => g.Id == id);
}
