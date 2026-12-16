using System.Diagnostics;
using System.Runtime.InteropServices;
using Oracle.ManagedDataAccess.Client;

var builder = WebApplication.CreateBuilder(args);

var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
    ?? ["http://localhost:5173", "http://localhost:3000"];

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
