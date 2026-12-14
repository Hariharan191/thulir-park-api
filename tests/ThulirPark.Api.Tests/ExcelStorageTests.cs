using ClosedXML.Excel;
using ThulirPark.Api.Common;
using ThulirPark.Api.Domain;
using ThulirPark.Api.Storage.Excel;

namespace ThulirPark.Api.Tests;

public sealed class ExcelStorageTests : IDisposable
{
    private readonly string _dir = Directory.CreateTempSubdirectory("thulir-tests-").FullName;
    private string FilePath => Path.Combine(_dir, "data", "test.xlsx");
    public void Dispose() => Directory.Delete(_dir, recursive: true);

    private ExcelWorkbook NewWorkbook() => new(FilePath, Sheets.All);

    [Fact]
    public async Task Creates_workbook_with_three_sheets_on_first_write()
    {
        var users = new ExcelUserRepository(NewWorkbook());
        await users.UpsertAsync(new AppUser { Email = "a@example.com", Name = "Asha", ProviderUserId = "g1" });

        using var wb = new XLWorkbook(FilePath);
        Assert.Equal(["Users", "Logins", "Scores"], wb.Worksheets.Select(w => w.Name));
        Assert.Equal("Id", wb.Worksheet("Users").Cell(1, 1).GetString());
    }

    [Fact]
    public async Task User_round_trips_and_updates_in_place()
    {
        var repo = new ExcelUserRepository(NewWorkbook());
        var user = await repo.UpsertAsync(new AppUser { Email = "a@example.com", Name = "Asha", ProviderUserId = "g1", LoginCount = 1 });
        user.LoginCount = 2;
        await repo.UpsertAsync(user);

        // A fresh workbook instance proves the data was really written to disk.
        var reloaded = await new ExcelUserRepository(NewWorkbook()).GetByProviderAsync("google", "g1");
        Assert.NotNull(reloaded);
        Assert.Equal("Asha", reloaded.Name);
        Assert.Equal(2, reloaded.LoginCount);
        var all = await repo.ListAsync(new PageRequest(), null);
        Assert.Equal(1, all.TotalCount);
    }

    [Fact]
    public async Task Survives_columns_reordered_by_hand_in_excel()
    {
        var repo = new ExcelScoreRepository(NewWorkbook());
        await repo.AddAsync(new ScoreEntry { UserId = "u1", PlayerName = "Asha", GameId = "quick-sums", Score = 42 });

        using (var wb = new XLWorkbook(FilePath))
        {
            var ws = wb.Worksheet("Scores");
            ws.Column(1).InsertColumnsBefore(1);
            ws.Cell(1, 1).Value = "Teacher notes";
            ws.Cell(2, 1).Value = "great job";
            wb.Save();
        }

        await repo.AddAsync(new ScoreEntry { UserId = "u1", PlayerName = "Asha", GameId = "quick-sums", Score = 50 });
        var page = await repo.ListForUserAsync("u1", null, new PageRequest());
        Assert.Equal([50, 42], page.Items.Select(s => s.Score));
    }

    [Fact]
    public async Task Concurrent_writes_are_not_lost()
    {
        var repo = new ExcelLoginRecordRepository(NewWorkbook());
        await Task.WhenAll(Enumerable.Range(0, 25).Select(i =>
            repo.AddAsync(new LoginRecord { Email = $"p{i}@example.com", Provider = "google", Success = true })));
        var page = await repo.ListAsync(new PageRequest(1, 100), null);
        Assert.Equal(25, page.TotalCount);
    }

    [Fact]
    public void Leaderboard_ranks_best_scores_and_shares_ties()
    {
        var t = DateTimeOffset.UtcNow;
        ScoreEntry S(string user, string game, int score, int min) =>
            new() { UserId = user, PlayerName = user, GameId = game, Score = score, PlayedAt = t.AddMinutes(min) };
        var scores = new[]
        {
            S("a", "g1", 10, 0), S("a", "g1", 30, 1), S("a", "g2", 20, 2),
            S("b", "g1", 30, 3),
            S("c", "g1", 5, 4),
        };

        var g1 = Leaderboard.Build(scores, "g1");
        Assert.Equal([("a", 30, 1), ("b", 30, 1), ("c", 5, 3)], g1.Select(r => (r.UserId, r.BestScore, r.Rank)));

        var all = Leaderboard.Build(scores, null);
        Assert.Equal(("a", 50), (all[0].UserId, all[0].BestScore));
    }
}
