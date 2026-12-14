# 🌱 Thulir Park — API

Thulir Park is split into three repositories:

| Repo | What |
|---|---|
| [thulir-park-api](https://github.com/Hariharan191/thulir-park-api) | ASP.NET Core (.NET 10) API: Google sign-in, JWT, Excel storage, paging |
| [thulir-park-web](https://github.com/Hariharan191/thulir-park-web) | React website (the games) |
| [thulir-park-android](https://github.com/Hariharan191/thulir-park-android) | Standalone Android app (React + Capacitor), its own copy of the games |

## How sign-in works

```
Browser / Android app                     API                                   Google
──────────────────────                    ───                                   ──────
1. "Sign in with Google" ───────────────────────────────────────────────────────▶ consent
2. ◀──────────────────────────────────────────────────────────────── Google ID token
3. POST /api/auth/google { idToken } ──▶  verify signature, audience, expiry ──▶ Google public keys
                                          upsert user in "Users" sheet
                                          add a row to the "Logins" sheet
4. ◀──────────────────── { accessToken (our JWT), user }
5. Every later call: Authorization: Bearer <JWT>
```

* **Web** uses the official Google button (`@react-oauth/google`).
* **Android** uses native Google sign-in (`@capgo/capacitor-social-login`), because Google blocks its sign-in page inside app WebViews.
* Both send the Google **ID token** to the API; the API never trusts the client's claims, it verifies the token itself.
* Failed sign-ins are recorded in the `Logins` sheet too.
* Emails listed in `Admin:Emails` get the **Admin** role and can see the Admin page (all users + sign-in log).

## 1. Set up Google OAuth (one time)

1. Go to [Google Cloud Console → APIs & Services → Credentials](https://console.cloud.google.com/apis/credentials).
2. Configure the **OAuth consent screen** (External, app name, support email; add test users while in Testing).
3. **Create credentials → OAuth client ID → Web application**.
   * Authorised JavaScript origins: `http://localhost:5173` and your real site URL.
   * Copy the client ID (`…apps.googleusercontent.com`). This is the **Web client ID**, used by the web app, the Android app and the API.
4. For the Android app, also create an **Android** OAuth client with package name `com.thulirpark.app` and the SHA-1 of your signing key
   (in thulir-park-android: `cd android && ./gradlew signingReport`). You do not paste this ID anywhere; it only has to exist.

No client secret is needed: the API only verifies ID tokens.

## 2. Run the API

Requires the [.NET 10 SDK](https://dotnet.microsoft.com/download).

```bash
cd src/ThulirPark.Api
dotnet user-secrets set "Jwt:SigningKey" "$(openssl rand -base64 48)"          # any 32+ char secret
dotnet user-secrets set "Authentication:Google:ClientIds:0" "YOUR_WEB_CLIENT_ID.apps.googleusercontent.com"
dotnet user-secrets set "Admin:Emails:0" "you@gmail.com"
dotnet run
```

* Swagger UI: <http://localhost:5080/swagger> (click **Authorize** and paste an `accessToken`).
* Data file: `src/ThulirPark.Api/data/thulir-park.xlsx` (created on first write, git-ignored).
* In Development, `appsettings.Development.json` provides a throwaway JWT key and turns on `POST /api/auth/dev`, so you can try everything before Google is set up.

## API reference

All list endpoints are paged: `?page=1&pageSize=20` (page size 1–100) and return

```json
{ "items": [...], "page": 1, "pageSize": 20, "totalCount": 57, "totalPages": 3, "hasNext": true, "hasPrevious": false }
```

| Method | Path | Auth | Purpose |
|---|---|---|---|
| POST | `/api/auth/google` | – (rate-limited) | Google ID token → JWT; records the login |
| POST | `/api/auth/dev` | – (Development only) | Sign in with name + email for local testing |
| GET | `/api/auth/me` | JWT | Current user |
| GET | `/api/games` | – | Game catalogue |
| POST | `/api/scores` | JWT | Save `{gameId, score, durationSeconds}` |
| GET | `/api/scores/me?gameId=` | JWT | My rounds, newest first (paged) |
| GET | `/api/leaderboard?gameId=` | JWT | Best score per player; without `gameId`, sum of each game's best (paged) |
| GET | `/api/admin/users?search=` | Admin | All users (paged) |
| GET | `/api/admin/logins?userId=` | Admin | Sign-in log, including failures (paged) |
| GET | `/health` | – | Health check |

Errors use RFC 7807 problem details. If the workbook is open and locked in Excel, writes return **503** with a "close it in Excel" message.

## Excel storage, and moving to a database later

The workbook has three sheets, one row per record, with a header row:

* **Users** — Id, Email, Name, PictureUrl, Provider, ProviderUserId, Role, CreatedAt, LastLoginAt, LoginCount
* **Logins** — Id, LoggedInAt, UserId, Email, Provider, Success, FailureReason, IpAddress, UserAgent
* **Scores** — Id, PlayedAt, UserId, PlayerName, GameId, Score, MaxScore, DurationSeconds

Columns are matched by header name, so you can reorder columns or add your own notes columns in Excel.
All access goes through one lock and saves via a temp file, so concurrent requests do not overwrite each other.
Excel is fine for a small group of players on a single API instance; move to a database before you run more than one instance.

**To switch to a database**, nothing outside `Storage/` changes:

1. Add EF Core (e.g. `Microsoft.EntityFrameworkCore.SqlServer` or `Npgsql.EntityFrameworkCore.PostgreSQL`).
2. Implement `IUserRepository`, `ILoginRecordRepository`, `IScoreRepository` (`Storage/Repositories.cs`). Reuse `Leaderboard.Build` rules or write the equivalent SQL.
3. Add a `case "SqlServer":` in `Storage/StorageServiceCollectionExtensions.cs` and set `"Storage": { "Provider": "SqlServer" }`.
4. Copy existing rows across with a one-off script that reads the workbook through the Excel repositories and writes through the new ones.

## CI/CD

`.github/workflows/ci-cd.yml` runs on every push and pull request: restore, build, test (results uploaded), publish.
On `main` it also builds the `Dockerfile` and pushes `ghcr.io/<owner>/thulir-park-api-server:latest` and `:<sha>`.

```bash
docker run -p 8080:8080 -v thulir-data:/app/data \
  -e Jwt__SigningKey=... \
  -e Authentication__Google__ClientIds__0=YOUR_WEB_CLIENT_ID.apps.googleusercontent.com \
  -e Admin__Emails__0=you@gmail.com \
  -e Cors__AllowedOrigins__0=https://your-site.example \
  ghcr.io/<owner>/thulir-park-api-server:latest
```

## Security notes

* Never commit `Jwt:SigningKey`; use user-secrets locally and environment variables / a secret store in production.
* `POST /api/auth/dev` only works when `DevLogin:Enabled=true` **and** the environment is Development.
* Sign-in is rate-limited per IP (`RateLimiting:AuthPerMinute`).
* The JWT is kept in `localStorage` for simplicity and expires after `Jwt:ExpiryMinutes` (8 h). For a larger public launch, consider an HttpOnly refresh-token cookie.
* Children's data: Google accounts require users to be 13+ (or a parent-managed Family Link account). The UI asks a grown-up to sign in. Check COPPA/GDPR-K rules for your audience before going public.
