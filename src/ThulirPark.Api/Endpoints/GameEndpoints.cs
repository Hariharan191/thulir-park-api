using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using ThulirPark.Api.Common;
using ThulirPark.Api.Domain;
using ThulirPark.Api.Storage;

namespace ThulirPark.Api.Endpoints;

public static class GameEndpoints
{
    public static void MapGameEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/games", () => TypedResults.Ok(GameCatalog.All))
            .WithTags("Games").WithSummary("All games").AllowAnonymous();

        var scores = app.MapGroup("/api/scores").WithTags("Scores").RequireAuthorization();

        scores.MapPost("/", async Task<Results<Created<ScoreDto>, ValidationProblem>> (
            SubmitScoreRequest req, ClaimsPrincipal principal, IScoreRepository repo, TimeProvider clock, CancellationToken ct) =>
        {
            var game = GameCatalog.Find(req.GameId ?? "");
            var errors = new Dictionary<string, string[]>();
            if (game is null) errors["gameId"] = ["Unknown game."];
            else if (req.Score < 0 || req.Score > game.MaxScore) errors["score"] = [$"Score must be between 0 and {game.MaxScore}."];
            if (req.DurationSeconds is < 0 or > 3600) errors["durationSeconds"] = ["Duration must be between 0 and 3600 seconds."];
            if (errors.Count > 0) return TypedResults.ValidationProblem(errors);

            var entry = new ScoreEntry
            {
                UserId = principal.UserId(),
                PlayerName = principal.FindFirstValue("name") ?? "Player",
                GameId = game!.Id,
                Score = req.Score,
                MaxScore = game.MaxScore,
                DurationSeconds = req.DurationSeconds,
                PlayedAt = clock.GetUtcNow(),
            };
            await repo.AddAsync(entry, ct);
            return TypedResults.Created($"/api/scores/{entry.Id}", ScoreDto.From(entry));
        }).WithSummary("Save the score of a finished round");

        scores.MapGet("/me", async (ClaimsPrincipal principal, IScoreRepository repo, string? gameId, int? page, int? pageSize, CancellationToken ct) =>
        {
            var result = await repo.ListForUserAsync(principal.UserId(), gameId, PageRequest.From(page, pageSize), ct);
            return TypedResults.Ok(result.Map(ScoreDto.From));
        }).WithSummary("My score history, newest first (paged)");

        app.MapGet("/api/leaderboard", async (IScoreRepository repo, string? gameId, int? page, int? pageSize, CancellationToken ct) =>
            TypedResults.Ok(await repo.LeaderboardAsync(gameId, PageRequest.From(page, pageSize), ct)))
            .WithTags("Scores")
            .RequireAuthorization()
            .WithSummary("Leaderboard (paged). With gameId: best score per player. Without: sum of best scores across games.");
    }
}
