using ThulirPark.Api.Common;
using ThulirPark.Api.Domain;

namespace ThulirPark.Api.Storage;

// The API only talks to these interfaces. Today they are backed by an Excel workbook
// (see Storage/Excel). To move to a database, add new implementations (for example with
// EF Core) and change the registration in StorageServiceCollectionExtensions.

public interface IUserRepository
{
    Task<AppUser?> GetByIdAsync(string id, CancellationToken ct = default);
    Task<AppUser?> GetByProviderAsync(string provider, string providerUserId, CancellationToken ct = default);
    Task<AppUser> UpsertAsync(AppUser user, CancellationToken ct = default);
    Task<PagedResult<AppUser>> ListAsync(PageRequest page, string? search, CancellationToken ct = default);
}

public interface ILoginRecordRepository
{
    Task AddAsync(LoginRecord record, CancellationToken ct = default);
    Task<PagedResult<LoginRecord>> ListAsync(PageRequest page, string? userId, CancellationToken ct = default);
}

public interface IScoreRepository
{
    Task AddAsync(ScoreEntry entry, CancellationToken ct = default);
    Task<PagedResult<ScoreEntry>> ListForUserAsync(string userId, string? gameId, PageRequest page, CancellationToken ct = default);
    Task<PagedResult<LeaderboardRow>> LeaderboardAsync(string? gameId, PageRequest page, CancellationToken ct = default);
}

public sealed record LeaderboardRow(int Rank, string UserId, string PlayerName, string GameId, int BestScore, int GamesPlayed, DateTimeOffset LastPlayedAt);
