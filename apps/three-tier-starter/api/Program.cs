using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Oracle.ManagedDataAccess.Client;

var builder = WebApplication.CreateBuilder(args);

var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
    ?? ["http://localhost:5173", "http://localhost:3000", "http://localhost"];

builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
    {
        policy.WithOrigins(allowedOrigins)
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

var app = builder.Build();

app.UseCors("Frontend");

// --- Health endpoints ---

app.MapGet("/api/health", (IHostEnvironment env) =>
{
    return Results.Ok(new
    {
        status = "healthy",
        service = "ThreeTierApi",
        environment = env.EnvironmentName,
        dotnetVersion = RuntimeInformation.FrameworkDescription,
        timestampUtc = DateTime.UtcNow
    });
});

app.MapGet("/api/health/db", async (IConfiguration config, CancellationToken ct) =>
{
    var dbCheck = await CheckOracleHealthAsync(config, ct);
    return dbCheck.Connected
        ? Results.Ok(dbCheck)
        : Results.Json(dbCheck, statusCode: StatusCodes.Status503ServiceUnavailable);
});

app.MapGet("/api/health/summary", async (IHostEnvironment env, IConfiguration config, CancellationToken ct) =>
{
    var dbCheck = await CheckOracleHealthAsync(config, ct);
    return Results.Ok(new
    {
        api = new
        {
            status = "healthy",
            service = "ThreeTierApi",
            environment = env.EnvironmentName,
            dotnetVersion = RuntimeInformation.FrameworkDescription
        },
        database = dbCheck,
        timestampUtc = DateTime.UtcNow
    });
});

// --- Auth endpoints (PRD Section 3.1 & 6) ---

app.MapPost("/api/v1/auth/register", async (RegisterRequest request, IConfiguration config, CancellationToken ct) =>
{
    var email = request.Email?.Trim().ToLowerInvariant() ?? string.Empty;
    if (string.IsNullOrWhiteSpace(email) || !email.Contains('@'))
        return Results.BadRequest(new { error = "A valid email address is required." });

    if (string.IsNullOrEmpty(request.Password) || request.Password.Length < 8)
        return Results.BadRequest(new { error = "Password must be at least 8 characters long." });

    var timeZone = string.IsNullOrWhiteSpace(request.TimeZone) ? "UTC" : request.TimeZone.Trim();
    var connectionString = config.GetConnectionString("OracleDb");
    if (string.IsNullOrWhiteSpace(connectionString))
        return Results.Problem("Database connection is not configured.", statusCode: StatusCodes.Status503ServiceUnavailable);

    var passwordHash = PasswordHasher.Hash(request.Password);

    try
    {
        await using var conn = new OracleConnection(connectionString);
        await conn.OpenAsync(ct);

        await using var cmd = conn.CreateCommand();
        cmd.BindByName = true;
        cmd.CommandText = """
            INSERT INTO APP_USER (EMAIL, PASSWORD_HASH, TIME_ZONE)
            VALUES (:email, :passwordHash, :timeZone)
            RETURNING USER_ID INTO :userId
            """;
        cmd.Parameters.Add("email", OracleDbType.Varchar2).Value = email;
        cmd.Parameters.Add("passwordHash", OracleDbType.Varchar2).Value = passwordHash;
        cmd.Parameters.Add("timeZone", OracleDbType.Varchar2).Value = timeZone;
        var userIdParam = cmd.Parameters.Add("userId", OracleDbType.Decimal);
        userIdParam.Direction = System.Data.ParameterDirection.Output;

        await cmd.ExecuteNonQueryAsync(ct);

        var userId = Convert.ToInt64(((Oracle.ManagedDataAccess.Types.OracleDecimal)userIdParam.Value).Value);
        return Results.Created("/api/v1/auth/login", new { userId, email, timeZone });
    }
    catch (OracleException ex) when (ex.Number == 1)
    {
        return Results.Conflict(new { error = "An account with this email already exists." });
    }
});

app.MapPost("/api/v1/auth/login", async (LoginRequest request, IConfiguration config, CancellationToken ct) =>
{
    var email = request.Email?.Trim().ToLowerInvariant() ?? string.Empty;
    if (string.IsNullOrWhiteSpace(email) || string.IsNullOrEmpty(request.Password))
        return Results.BadRequest(new { error = "Email and password are required." });

    var connectionString = config.GetConnectionString("OracleDb");
    if (string.IsNullOrWhiteSpace(connectionString))
        return Results.Problem("Database connection is not configured.", statusCode: StatusCodes.Status503ServiceUnavailable);

    await using var conn = new OracleConnection(connectionString);
    await conn.OpenAsync(ct);

    await using var cmd = conn.CreateCommand();
    cmd.BindByName = true;
    cmd.CommandText = """
        SELECT USER_ID, EMAIL, PASSWORD_HASH, TIME_ZONE
        FROM APP_USER
        WHERE EMAIL = :email
        """;
    cmd.Parameters.Add("email", OracleDbType.Varchar2).Value = email;

    await using var reader = await cmd.ExecuteReaderAsync(ct);
    if (!await reader.ReadAsync(ct))
        return Results.Unauthorized();

    var userId = Convert.ToInt64(reader.GetDecimal(0));
    var storedEmail = reader.GetString(1);
    var storedHash = reader.GetString(2);
    var timeZone = reader.GetString(3);

    if (!PasswordHasher.Verify(request.Password, storedHash))
        return Results.Unauthorized();

    var jwtSecret = config["Jwt:Secret"] ?? "dev-only-change-me-super-secret-key-min-32-chars!";
    var lifetimeSeconds = 900; // 15 minutes
    var accessToken = JwtHelper.CreateToken(userId, storedEmail, jwtSecret, TimeSpan.FromSeconds(lifetimeSeconds));

    return Results.Ok(new
    {
        accessToken,
        tokenType = "Bearer",
        expiresInSeconds = lifetimeSeconds,
        user = new { userId, email = storedEmail, timeZone }
    });
});

app.MapPost("/api/v1/auth/logout", () =>
{
    // Stateless JWT logout: the React client clears its in-memory access token.
    return Results.NoContent();
});

app.Run();

static async Task<DatabaseHealthResult> CheckOracleHealthAsync(IConfiguration config, CancellationToken ct)
{
    var connectionString = config.GetConnectionString("OracleDb");
    if (string.IsNullOrWhiteSpace(connectionString))
    {
        return new DatabaseHealthResult(
            Connected: false,
            Status: "unconfigured",
            Message: "ConnectionStrings:OracleDb is not configured.",
            DatabaseName: null,
            ElapsedMs: 0,
            TimestampUtc: DateTime.UtcNow);
    }

    var sw = Stopwatch.StartNew();
    using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
    timeoutCts.CancelAfter(TimeSpan.FromSeconds(5));

    try
    {
        await using var conn = new OracleConnection(connectionString);
        await conn.OpenAsync(timeoutCts.Token);

        await using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT SYS_CONTEXT('USERENV', 'DB_NAME') FROM DUAL";
        var result = await cmd.ExecuteScalarAsync(timeoutCts.Token);

        sw.Stop();
        return new DatabaseHealthResult(
            Connected: true,
            Status: "connected",
            Message: "Oracle Database connection succeeded.",
            DatabaseName: result?.ToString(),
            ElapsedMs: sw.ElapsedMilliseconds,
            TimestampUtc: DateTime.UtcNow);
    }
    catch (Exception ex)
    {
        sw.Stop();
        return new DatabaseHealthResult(
            Connected: false,
            Status: "disconnected",
            Message: ex.Message,
            DatabaseName: null,
            ElapsedMs: sw.ElapsedMilliseconds,
            TimestampUtc: DateTime.UtcNow);
    }
}

internal sealed record DatabaseHealthResult(
    bool Connected,
    string Status,
    string Message,
    string? DatabaseName,
    long ElapsedMs,
    DateTime TimestampUtc);

internal sealed record RegisterRequest(string Email, string Password, string? TimeZone);
internal sealed record LoginRequest(string Email, string Password);

internal static class PasswordHasher
{
    private const int SaltSize = 16;
    private const int HashSize = 32;
    private const int Iterations = 100_000;

    public static string Hash(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, HashSize);
        return $"{Iterations}.{Convert.ToBase64String(salt)}.{Convert.ToBase64String(hash)}";
    }

    public static bool Verify(string password, string stored)
    {
        var parts = stored.Split('.');
        if (parts.Length != 3 || !int.TryParse(parts[0], out var iterations))
            return false;

        var salt = Convert.FromBase64String(parts[1]);
        var expectedHash = Convert.FromBase64String(parts[2]);
        var actualHash = Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256, expectedHash.Length);
        return CryptographicOperations.FixedTimeEquals(actualHash, expectedHash);
    }
}

internal static class JwtHelper
{
    public static string CreateToken(long userId, string email, string secret, TimeSpan lifetime)
    {
        var now = DateTimeOffset.UtcNow;
        var headerJson = JsonSerializer.Serialize(new { alg = "HS256", typ = "JWT" });
        var payloadJson = JsonSerializer.Serialize(new
        {
            sub = userId.ToString(),
            email,
            iat = now.ToUnixTimeSeconds(),
            exp = now.Add(lifetime).ToUnixTimeSeconds()
        });

        var unsignedToken = $"{Base64UrlEncode(Encoding.UTF8.GetBytes(headerJson))}.{Base64UrlEncode(Encoding.UTF8.GetBytes(payloadJson))}";
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
        var signature = hmac.ComputeHash(Encoding.UTF8.GetBytes(unsignedToken));
        return $"{unsignedToken}.{Base64UrlEncode(signature)}";
    }

    private static string Base64UrlEncode(byte[] bytes) =>
        Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}
