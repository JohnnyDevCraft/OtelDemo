using Microsoft.EntityFrameworkCore;

namespace OtelDemo.WebApi.Data;

internal static class DatabaseMigrationExtensions
{
    public static async Task MigrateWeatherDataAsync(this WebApplication app)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<WeatherDataDbContext>>();
        var dbContext = scope.ServiceProvider.GetRequiredService<WeatherDataDbContext>();

        logger.LogInformation("Applying pending WeatherData EF Core migrations.");
        await dbContext.Database.MigrateAsync();
        logger.LogInformation("WeatherData EF Core migrations applied.");
    }
}
