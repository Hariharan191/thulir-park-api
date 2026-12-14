namespace ThulirPark.Api.Auth;

public sealed class JwtOptions
{
    public const string Section = "Jwt";
    public string Issuer { get; set; } = "thulir-park-api";
    public string Audience { get; set; } = "thulir-park-clients";
    /// <summary>HMAC key, at least 32 characters. Set it with user-secrets or the Jwt__SigningKey env var. Never commit it.</summary>
    public string SigningKey { get; set; } = "";
    public int ExpiryMinutes { get; set; } = 480;
}

public sealed class GoogleAuthOptions
{
    public const string Section = "Authentication:Google";
    /// <summary>OAuth client ids whose ID tokens we accept (the Web client id; add others if needed).</summary>
    public string[] ClientIds { get; set; } = [];
}

public sealed class AdminOptions
{
    public const string Section = "Admin";
    /// <summary>Google accounts that get the Admin role on sign-in.</summary>
    public string[] Emails { get; set; } = [];
}

public sealed class DevLoginOptions
{
    public const string Section = "DevLogin";
    /// <summary>Allows POST /api/auth/dev. Only honoured when the environment is Development.</summary>
    public bool Enabled { get; set; }
}
