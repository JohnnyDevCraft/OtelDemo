using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Http;
using OtelDemo.WebApi.Data;
using OtelDemo.WebApi.Telemetry;

namespace OtelDemo.WebApi.Clients;

internal sealed class OpenMeteoClient(
    HttpClient httpClient,
    WeatherMetrics metrics,
    ILogger<OpenMeteoClient> logger)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<GeocodedLocation?> GeocodeAsync(string zipCode, CancellationToken cancellationToken)
    {
        var uri = $"https://geocoding-api.open-meteo.com/v1/search?name={Uri.EscapeDataString(zipCode)}&count=1&language=en&countryCode=US";
        var stopwatch = Stopwatch.StartNew();

        logger.LogInformation("Pulling geolocation data from Open-Meteo. ZipCode: {ZipCode}; Reason: Location cache did not contain ZIP code.", zipCode);

        using var response = await httpClient.GetAsync(uri, cancellationToken);
        stopwatch.Stop();
        var durationMs = stopwatch.Elapsed.TotalMilliseconds;
        metrics.RecordGeocoding(durationMs, (int)response.StatusCode, response.IsSuccessStatusCode ? "success" : "failure");

        logger.LogInformation(
            "Open-Meteo geocoding request completed. ZipCode: {ZipCode}; StatusCode: {StatusCode}; DurationMs: {DurationMs}",
            zipCode,
            (int)response.StatusCode,
            durationMs);

        if ((int)response.StatusCode == StatusCodes.Status429TooManyRequests)
        {
            throw new OpenMeteoRateLimitException("Open-Meteo geocoding rate limit response received.");
        }

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadAsStringAsync(cancellationToken);
            throw new OpenMeteoProviderException($"Open-Meteo geocoding failed with status {(int)response.StatusCode}: {error}");
        }

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        var payload = await JsonSerializer.DeserializeAsync<OpenMeteoGeocodingResponse>(stream, JsonOptions, cancellationToken);
        var result = payload?.Results?.FirstOrDefault();

        if (result is null)
        {
            logger.LogInformation("Open-Meteo geocoding returned no location. ZipCode: {ZipCode}", zipCode);
            return null;
        }

        return new GeocodedLocation(
            result.Name,
            result.Admin1 ?? result.Country ?? string.Empty,
            zipCode,
            result.Latitude,
            result.Longitude,
            string.IsNullOrWhiteSpace(result.Timezone) ? "UTC" : result.Timezone);
    }

    public async Task<IReadOnlyList<ArchiveTemperature>> GetArchiveAsync(
        Location location,
        DateOnly startDate,
        DateOnly endDate,
        CancellationToken cancellationToken)
    {
        var daily = "temperature_2m_max,temperature_2m_min";
        var uri = string.Create(CultureInfo.InvariantCulture, $"https://archive-api.open-meteo.com/v1/archive?latitude={location.Latitude}&longitude={location.Longitude}&start_date={startDate:yyyy-MM-dd}&end_date={endDate:yyyy-MM-dd}&daily={daily}&temperature_unit=fahrenheit&timezone={Uri.EscapeDataString(location.Timezone)}");
        var stopwatch = Stopwatch.StartNew();

        logger.LogInformation(
            "Pulling historical temperature data from Open-Meteo. LocationId: {LocationId}; ZipCode: {ZipCode}; StartDate: {StartDate}; EndDate: {EndDate}; Reason: Temperature cache did not contain all required observations.",
            location.LocationId,
            location.ZipCode,
            startDate,
            endDate);

        using var response = await httpClient.GetAsync(uri, cancellationToken);
        stopwatch.Stop();
        var durationMs = stopwatch.Elapsed.TotalMilliseconds;
        metrics.RecordArchive(durationMs, (int)response.StatusCode, response.IsSuccessStatusCode ? "success" : "failure");

        logger.LogInformation(
            "Open-Meteo archive request completed. LocationId: {LocationId}; StatusCode: {StatusCode}; DurationMs: {DurationMs}",
            location.LocationId,
            (int)response.StatusCode,
            durationMs);

        if ((int)response.StatusCode == StatusCodes.Status429TooManyRequests)
        {
            throw new OpenMeteoRateLimitException("Open-Meteo archive rate limit response received.");
        }

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadAsStringAsync(cancellationToken);
            throw new OpenMeteoProviderException($"Open-Meteo archive failed with status {(int)response.StatusCode}: {error}");
        }

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        var payload = await JsonSerializer.DeserializeAsync<OpenMeteoArchiveResponse>(stream, JsonOptions, cancellationToken);

        return payload?.Daily?.ToTemperatures() ?? [];
    }
}

internal sealed record GeocodedLocation(
    string Name,
    string State,
    string ZipCode,
    double Latitude,
    double Longitude,
    string Timezone);

internal sealed record ArchiveTemperature(DateOnly Date, decimal High, decimal Low);

internal sealed class OpenMeteoProviderException(string message) : Exception(message);

internal sealed class OpenMeteoRateLimitException(string message) : Exception(message);

internal sealed class OpenMeteoGeocodingResponse
{
    [JsonPropertyName("results")]
    public List<OpenMeteoGeocodingResult>? Results { get; set; }
}

internal sealed class OpenMeteoGeocodingResult
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("latitude")]
    public double Latitude { get; set; }

    [JsonPropertyName("longitude")]
    public double Longitude { get; set; }

    [JsonPropertyName("timezone")]
    public string? Timezone { get; set; }

    [JsonPropertyName("admin1")]
    public string? Admin1 { get; set; }

    [JsonPropertyName("country")]
    public string? Country { get; set; }
}

internal sealed class OpenMeteoArchiveResponse
{
    [JsonPropertyName("daily")]
    public OpenMeteoDailyArchive? Daily { get; set; }
}

internal sealed class OpenMeteoDailyArchive
{
    [JsonPropertyName("time")]
    public List<string> Time { get; set; } = [];

    [JsonPropertyName("temperature_2m_max")]
    public List<decimal?> TemperatureMax { get; set; } = [];

    [JsonPropertyName("temperature_2m_min")]
    public List<decimal?> TemperatureMin { get; set; } = [];

    public IReadOnlyList<ArchiveTemperature> ToTemperatures()
    {
        var temperatures = new List<ArchiveTemperature>();
        var count = Math.Min(Time.Count, Math.Min(TemperatureMax.Count, TemperatureMin.Count));

        for (var index = 0; index < count; index++)
        {
            if (TemperatureMax[index] is not { } high || TemperatureMin[index] is not { } low)
            {
                continue;
            }

            if (!DateOnly.TryParseExact(Time[index], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
            {
                continue;
            }

            temperatures.Add(new ArchiveTemperature(date, high, low));
        }

        return temperatures;
    }
}
