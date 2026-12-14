using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using ThulirPark.Api.Auth;
using ThulirPark.Api.Common;
using ThulirPark.Api.Endpoints;
using ThulirPark.Api.Storage;

namespace ThulirPark.Api.Tests;

/// <summary>Runs the real API in memory with a temp Excel file and a fake Google validator.</summary>
public sealed class ApiFactory : WebApplicationFactory<Program>
{
    public string Dir { get; } = Directory.CreateTempSubdirectory("thulir-api-").FullName;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("Storage:Excel:FilePath", Path.Combine(Dir, "api.xlsx"));
        builder.UseSetting("Admin:Emails:0", "admin@example.com");
        builder.UseSetting("RateLimiting:AuthPerMinute", "1000");
        builder.ConfigureServices(s => s.Replace(ServiceDescriptor.Singleton<IGoogleTokenValidator, FakeGoogle>()));
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        try { Directory.Delete(Dir, true); } catch (IOException) { }
    }

    private sealed class FakeGoogle : IGoogleTokenValidator
    {
        // "good:<email>" is a valid token in tests; anything else is rejected.
        public Task<ExternalIdentity?> ValidateAsync(string idToken, CancellationToken ct) =>
            Task.FromResult(idToken.StartsWith("good:")
                ? new ExternalIdentity("google", "sub-" + idToken[5..], idToken[5..], "Kid " + idToken[5..], null)
                : null);
    }
}

public sealed class ApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private async Task<HttpClient> SignedIn(string email)
    {
        var client = factory.CreateClient();
        var res = await client.PostAsJsonAsync("/api/auth/google", new GoogleLoginRequest("good:" + email));
        res.EnsureSuccessStatusCode();
        var login = await res.Content.ReadFromJsonAsync<LoginResponse>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login!.AccessToken);
        return client;
    }

    [Fact]
    public async Task Google_login_issues_jwt_and_records_login()
    {
        var client = await SignedIn("asha@example.com");
        var me = await client.GetFromJsonAsync<UserDto>("/api/auth/me");
        Assert.Equal("asha@example.com", me!.Email);
        Assert.Equal("Player", me.Role);

        var admin = await SignedIn("admin@example.com");
        var logins = await admin.GetFromJsonAsync<PagedResult<Domain.LoginRecord>>("/api/admin/logins?pageSize=100");
        Assert.Contains(logins!.Items, l => l.Email == "asha@example.com" && l.Success);
    }

    [Fact]
    public async Task Bad_google_token_is_401_and_logged_as_failure()
    {
        var res = await factory.CreateClient().PostAsJsonAsync("/api/auth/google", new GoogleLoginRequest("forged"));
        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);

        var admin = await SignedIn("admin@example.com");
        var logins = await admin.GetFromJsonAsync<PagedResult<Domain.LoginRecord>>("/api/admin/logins?pageSize=100");
        Assert.Contains(logins!.Items, l => !l.Success);
    }

    [Fact]
    public async Task Protected_endpoints_need_a_token()
    {
        var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/scores/me")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/leaderboard")).StatusCode);
    }

    [Fact]
    public async Task Players_cannot_use_admin_endpoints()
    {
        var client = await SignedIn("kid@example.com");
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/admin/users")).StatusCode);
    }

    [Fact]
    public async Task Scores_are_validated_saved_and_paged()
    {
        var client = await SignedIn("ravi@example.com");
        Assert.Equal(HttpStatusCode.BadRequest,
            (await client.PostAsJsonAsync("/api/scores", new SubmitScoreRequest("no-such-game", 5, 10))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await client.PostAsJsonAsync("/api/scores", new SubmitScoreRequest("count-the-stars", 9999, 10))).StatusCode);

        for (var i = 1; i <= 5; i++)
            Assert.Equal(HttpStatusCode.Created,
                (await client.PostAsJsonAsync("/api/scores", new SubmitScoreRequest("count-the-stars", i * 10, 30))).StatusCode);

        var page2 = await client.GetFromJsonAsync<PagedResult<ScoreDto>>("/api/scores/me?page=2&pageSize=2");
        Assert.Equal(5, page2!.TotalCount);
        Assert.Equal(3, page2.TotalPages);
        Assert.Equal([30, 20], page2.Items.Select(s => s.Score));

        var board = await client.GetFromJsonAsync<PagedResult<LeaderboardRow>>("/api/leaderboard?gameId=count-the-stars");
        Assert.Contains(board!.Items, r => r.PlayerName == "Kid ravi@example.com" && r.BestScore == 50);
    }

    [Fact]
    public async Task Dev_login_works_in_development()
    {
        var res = await factory.CreateClient().PostAsJsonAsync("/api/auth/dev", new DevLoginRequest("Tester", "tester@example.com"));
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
    }

    [Fact]
    public async Task Games_and_health_are_public()
    {
        var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/health")).StatusCode);
        var games = await client.GetFromJsonAsync<List<Domain.GameInfo>>("/api/games");
        Assert.Equal(6, games!.Count);
    }
}
