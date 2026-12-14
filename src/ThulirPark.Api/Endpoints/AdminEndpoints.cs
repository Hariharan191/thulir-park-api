using ThulirPark.Api.Common;
using ThulirPark.Api.Storage;

namespace ThulirPark.Api.Endpoints;

public static class AdminEndpoints
{
    public static void MapAdminEndpoints(this IEndpointRouteBuilder app)
    {
        var admin = app.MapGroup("/api/admin").WithTags("Admin").RequireAuthorization("Admin");

        admin.MapGet("/users", async (IUserRepository users, string? search, int? page, int? pageSize, CancellationToken ct) =>
            TypedResults.Ok((await users.ListAsync(PageRequest.From(page, pageSize), search, ct)).Map(AdminUserDto.From)))
            .WithSummary("All users, most recently active first (paged)");

        admin.MapGet("/logins", async (ILoginRecordRepository logins, string? userId, int? page, int? pageSize, CancellationToken ct) =>
            TypedResults.Ok(await logins.ListAsync(PageRequest.From(page, pageSize), userId, ct)))
            .WithSummary("Sign-in history, newest first (paged)");
    }
}
