using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using OtelDemo.WebApi.Clients;
using OtelDemo.WebApi.Data;
using OtelDemo.WebApi.Endpoints;
using OtelDemo.WebApi.Services;
using OtelDemo.WebApi.Telemetry;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddMetrics();
builder.Services.AddSingleton<SqlConnectivityProbe>();
builder.Services.AddCors(options =>
{
    options.AddPolicy("LocalAngular", policy =>
    {
        policy.AllowAnyHeader()
            .AllowAnyMethod()
            .SetIsOriginAllowed(origin => Uri.TryCreate(origin, UriKind.Absolute, out var uri)
                && (uri.Host.Equals("localhost", StringComparison.OrdinalIgnoreCase)
                    || uri.Host.Equals("127.0.0.1", StringComparison.OrdinalIgnoreCase)));
    });
});
builder.Services.AddDbContext<WeatherDataDbContext>(options =>
{
    options.UseSqlServer(builder.Configuration.GetConnectionString("WeatherData"));
});
builder.Services.AddHttpClient<OpenMeteoClient>();
builder.Services.AddScoped<WeatherDataStore>();
builder.Services.AddScoped<TemperatureStatisticsService>();
builder.Services.AddSingleton<WeatherMetrics>();

builder.Logging.AddFilter("OtelDemo", LogLevel.Debug);

var app = builder.Build();

await app.MigrateWeatherDataAsync();

app.Logger.LogInformation(
    "Starting OtelDemo WebApi with environment {EnvironmentName}. Datadog OTLP configured: {DatadogConfigured}",
    app.Environment.EnvironmentName,
    !string.IsNullOrWhiteSpace(app.Configuration["OTELDEMO_DATADOG_OTLP_ENDPOINT"]));

app.MapOpenApi();
app.MapScalarApiReference(options =>
{
    options.Title = "OtelDemo API";
    options.Theme = ScalarTheme.Mars;
});

app.UseCors("LocalAngular");

app.MapGet("/", () => Results.Ok(new
{
    service = "OtelDemo.WebApi",
    status = "running",
    checkedAtUtc = DateTimeOffset.UtcNow
}))
.WithName("GetApiStatus")
.WithTags("Bootstrap");

app.MapGet("/api/bootstrap/sql-connectivity", async (
    SqlConnectivityProbe probe,
    ILoggerFactory loggerFactory,
    CancellationToken cancellationToken) =>
{
    var logger = loggerFactory.CreateLogger("OtelDemo.Bootstrap.SqlConnectivity");
    logger.LogInformation("SQL connectivity probe requested.");

    var result = await probe.CheckAsync(cancellationToken);

    logger.LogInformation(
        "SQL connectivity probe completed. Database: {Database}; Connected: {Connected}; CheckedAtUtc: {CheckedAtUtc}",
        result.Database,
        result.Connected,
        result.CheckedAtUtc);

    return result.Connected
        ? Results.Ok(result)
        : Results.Problem(
            title: "SQL connectivity check failed",
            detail: result.Error,
            statusCode: StatusCodes.Status503ServiceUnavailable);
})
.WithName("CheckSqlConnectivity")
.WithTags("Bootstrap")
.Produces<SqlConnectivityResponse>()
.ProducesProblem(StatusCodes.Status503ServiceUnavailable);

app.MapDefaultEndpoints();
app.MapTemperatureStatisticsEndpoints();

app.Run();

internal sealed class SqlConnectivityProbe(
    IConfiguration configuration,
    ILogger<SqlConnectivityProbe> logger)
{
    public async Task<SqlConnectivityResponse> CheckAsync(CancellationToken cancellationToken)
    {
        var checkedAtUtc = DateTimeOffset.UtcNow;
        var connectionString = configuration.GetConnectionString("WeatherData");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            logger.LogWarning("WeatherData connection string is missing.");
            return new SqlConnectivityResponse("WeatherData", false, null, checkedAtUtc, "Connection string 'WeatherData' is not configured.");
        }

        try
        {
            await using var connection = new SqlConnection(connectionString);
            await connection.OpenAsync(cancellationToken);

            await using var command = connection.CreateCommand();
            command.CommandText = "SELECT @@VERSION";

            var serverVersion = (string?)await command.ExecuteScalarAsync(cancellationToken);

            logger.LogInformation("Connected to WeatherData SQL Server. ServerVersion: {ServerVersion}", serverVersion);
            return new SqlConnectivityResponse("WeatherData", true, serverVersion, checkedAtUtc, null);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "SQL connectivity probe failed.");
            return new SqlConnectivityResponse("WeatherData", false, null, checkedAtUtc, ex.Message);
        }
    }
}

internal sealed record SqlConnectivityResponse(
    string Database,
    bool Connected,
    string? ServerVersion,
    DateTimeOffset CheckedAtUtc,
    string? Error);
