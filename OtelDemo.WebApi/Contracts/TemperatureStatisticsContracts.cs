namespace OtelDemo.WebApi.Contracts;

internal sealed record TemperatureStatisticsResponse(
    LocationResponse Location,
    string ZipCode,
    DateOnly ForDate,
    SourceSummaryResponse SourceSummary,
    IReadOnlyList<TemperatureSeriesPointResponse> Highs,
    IReadOnlyList<TemperatureSeriesPointResponse> Lows,
    bool IsComplete,
    int ExpectedYearCount,
    int ActualYearCount);

internal sealed record LocationResponse(
    string Name,
    string State,
    string ZipCode,
    double Latitude,
    double Longitude);

internal sealed record SourceSummaryResponse(
    string LocationSource,
    int TemperatureCacheHitCount,
    int TemperatureExternalFetchCount,
    int TemperatureMissingCount);

internal sealed record TemperatureSeriesPointResponse(
    int Year,
    DateOnly Date,
    decimal Value);
