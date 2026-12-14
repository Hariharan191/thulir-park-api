using ThulirPark.Api.Common;
using ThulirPark.Api.Domain;

namespace ThulirPark.Api.Storage.Excel;

public sealed class ExcelUserRepository(ExcelWorkbook workbook) : IUserRepository
{
    public async Task<AppUser?> GetByIdAsync(string id, CancellationToken ct = default) =>
        (await workbook.ReadAllAsync(Sheets.Users, ct)).FirstOrDefault(u => u.Id == id);

    public async Task<AppUser?> GetByProviderAsync(string provider, string providerUserId, CancellationToken ct = default) =>
        (await workbook.ReadAllAsync(Sheets.Users, ct))
            .FirstOrDefault(u => u.Provider == provider && u.ProviderUserId == providerUserId);

    public Task<AppUser> UpsertAsync(AppUser user, CancellationToken ct = default) =>
        workbook.UpdateAsync(Sheets.Users, users =>
        {
            var index = users.FindIndex(u => u.Id == user.Id);
            if (index >= 0) users[index] = user; else users.Add(user);
            return user;
        }, ct);

    public async Task<PagedResult<AppUser>> ListAsync(PageRequest page, string? search, CancellationToken ct = default)
    {
        IEnumerable<AppUser> users = await workbook.ReadAllAsync(Sheets.Users, ct);
        if (!string.IsNullOrWhiteSpace(search))
            users = users.Where(u => u.Name.Contains(search, StringComparison.OrdinalIgnoreCase)
                                  || u.Email.Contains(search, StringComparison.OrdinalIgnoreCase));
        return users.OrderByDescending(u => u.LastLoginAt).ToPage(page);
    }
}

public sealed class ExcelLoginRecordRepository(ExcelWorkbook workbook) : ILoginRecordRepository
{
    public Task AddAsync(LoginRecord record, CancellationToken ct = default) =>
        workbook.AppendAsync(Sheets.Logins, record, ct);

    public async Task<PagedResult<LoginRecord>> ListAsync(PageRequest page, string? userId, CancellationToken ct = default)
    {
        IEnumerable<LoginRecord> rows = await workbook.ReadAllAsync(Sheets.Logins, ct);
        if (!string.IsNullOrWhiteSpace(userId)) rows = rows.Where(l => l.UserId == userId);
        return rows.OrderByDescending(l => l.LoggedInAt).ToPage(page);
    }
}

public sealed class ExcelScoreRepository(ExcelWorkbook workbook) : IScoreRepository
{
    public Task AddAsync(ScoreEntry entry, CancellationToken ct = default) =>
        workbook.AppendAsync(Sheets.Scores, entry, ct);

    public async Task<PagedResult<ScoreEntry>> ListForUserAsync(string userId, string? gameId, PageRequest page, CancellationToken ct = default)
    {
        var rows = (await workbook.ReadAllAsync(Sheets.Scores, ct)).Where(s => s.UserId == userId);
        if (!string.IsNullOrWhiteSpace(gameId)) rows = rows.Where(s => s.GameId == gameId);
        return rows.OrderByDescending(s => s.PlayedAt).ToPage(page);
    }

    public async Task<PagedResult<LeaderboardRow>> LeaderboardAsync(string? gameId, PageRequest page, CancellationToken ct = default)
    {
        var scores = await workbook.ReadAllAsync(Sheets.Scores, ct);
        return Leaderboard.Build(scores, gameId).ToPage(page);
    }
}

/// <summary>
/// Leaderboard rules, shared by every storage backend:
/// for one game, a player's best score; for all games, the sum of each game's best score.
/// </summary>
public static class Leaderboard
{
    public static List<LeaderboardRow> Build(IEnumerable<ScoreEntry> scores, string? gameId)
    {
        var filtered = string.IsNullOrWhiteSpace(gameId) ? scores : scores.Where(s => s.GameId == gameId);
        var perPlayer = filtered
            .GroupBy(s => s.UserId)
            .Select(player =>
            {
                var latest = player.MaxBy(s => s.PlayedAt)!;
                var best = player.GroupBy(s => s.GameId).Sum(g => g.Max(s => s.Score));
                return (UserId: player.Key, latest.PlayerName, Best: best, Count: player.Count(), Last: latest.PlayedAt);
            })
            .OrderByDescending(p => p.Best).ThenBy(p => p.Last)
            .ToList();

        var rows = new List<LeaderboardRow>(perPlayer.Count);
        for (var i = 0; i < perPlayer.Count; i++)
        {
            var p = perPlayer[i];
            // Players with the same score share a rank (1, 2, 2, 4).
            var rank = i > 0 && perPlayer[i - 1].Best == p.Best ? rows[i - 1].Rank : i + 1;
            rows.Add(new LeaderboardRow(rank, p.UserId, p.PlayerName, gameId ?? "all", p.Best, p.Count, p.Last));
        }
        return rows;
    }
}
