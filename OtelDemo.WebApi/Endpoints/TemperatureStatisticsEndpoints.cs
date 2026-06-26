using OtelDemo.WebApi.Clients;
using OtelDemo.WebApi.Contracts;
using OtelDemo.WebApi.Services;

namespace OtelDemo.WebApi.Endpoints;

internal static class TemperatureStatisticsEndpoints
{
    public static IEndpointRouteBuilder MapTemperatureStatisticsEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/weather")
            .WithTags("Weather");

        group.MapGet("/temperature-statistics", GetTemperatureStatisticsAsync)
            .WithName("GetTemperatureStatistics")
            .Produces<TemperatureStatisticsResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .ProducesProblem(StatusCodes.Status502BadGateway);

        return endpoints;
    }

    private static async Task<IResult> GetTemperatureStatisticsAsync(
        string zipCode,
        DateOnly? forDate,
        TemperatureStatisticsService service,
        ILoggerFactory loggerFactory,
        CancellationToken cancellationToken)
    {
        var logger = loggerFactory.CreateLogger("OtelDemo.Weather.TemperatureStatisticsEndpoint");

        try
        {
            var response = await service.GetAsync(zipCode.Trim(), forDate, cancellationToken);
            logger.LogInformation(
                "Temperature statistics response shaped for UI. ZipCode: {ZipCode}; ActualYearCount: {ActualYearCount}; IsComplete: {IsComplete}",
                response.ZipCode,
                response.ActualYearCount,
                response.IsComplete);

            return Results.Ok(response);
        }
        catch (InvalidZipCodeException ex)
        {
            logger.LogWarning(ex, "Invalid ZIP code rejected. ZipCode: {ZipCode}", zipCode);
            return Results.Problem(
                title: "Invalid ZIP code",
                detail: ex.Message,
                statusCode: StatusCodes.Status400BadRequest);
        }
        catch (LocationNotFoundException ex)
        {
            logger.LogWarning(ex, "No location found for ZIP code. ZipCode: {ZipCode}", zipCode);
            return Results.Problem(
                title: "Location not found",
                detail: ex.Message,
                statusCode: StatusCodes.Status404NotFound);
        }
        catch (OpenMeteoRateLimitException ex)
        {
            logger.LogWarning(ex, "Open-Meteo rate limit response mapped to ProblemDetails.");
            return Results.Problem(
                title: "Weather provider rate limit reached",
                detail: ex.Message,
                statusCode: StatusCodes.Status429TooManyRequests);
        }
        catch (OpenMeteoProviderException ex)
        {
            logger.LogError(ex, "Open-Meteo provider failure mapped to ProblemDetails.");
            return Results.Problem(
                title: "Weather provider failure",
                detail: ex.Message,
                statusCode: StatusCodes.Status502BadGateway);
        }
    }
}
