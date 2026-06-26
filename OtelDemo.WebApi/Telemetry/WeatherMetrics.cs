using System.Diagnostics.Metrics;

namespace OtelDemo.WebApi.Telemetry;

internal sealed class WeatherMetrics
{
    public const string MeterName = "OtelDemo.Weather";

    private readonly Histogram<double> _datasetCacheDuration;
    private readonly Histogram<double> _locationCacheDuration;
    private readonly Histogram<double> _temperatureCacheDuration;
    private readonly Histogram<double> _geocodingDuration;
    private readonly Histogram<double> _archiveDuration;

    public WeatherMetrics(IMeterFactory meterFactory)
    {
        var meter = meterFactory.Create(MeterName);

        _datasetCacheDuration = meter.CreateHistogram<double>("weather.dataset_cache.duration_ms", "ms", "Dataset cache lookup duration.");
        _locationCacheDuration = meter.CreateHistogram<double>("weather.location_cache.duration_ms", "ms", "Location cache lookup duration.");
        _temperatureCacheDuration = meter.CreateHistogram<double>("weather.temperature_cache.duration_ms", "ms", "Temperature observation cache lookup duration.");
        _geocodingDuration = meter.CreateHistogram<double>("weather.open_meteo.geocoding.duration_ms", "ms", "Open-Meteo geocoding call duration.");
        _archiveDuration = meter.CreateHistogram<double>("weather.open_meteo.archive.duration_ms", "ms", "Open-Meteo archive call duration.");
    }

    public void RecordDatasetCache(double durationMs, string result)
    {
        _datasetCacheDuration.Record(durationMs, new KeyValuePair<string, object?>("result", result));
    }

    public void RecordLocationCache(double durationMs, string result, string source)
    {
        _locationCacheDuration.Record(
            durationMs,
            new KeyValuePair<string, object?>("result", result),
            new KeyValuePair<string, object?>("source", source));
    }

    public void RecordTemperatureCache(double durationMs, int hitCount, int missingCount)
    {
        _temperatureCacheDuration.Record(
            durationMs,
            new KeyValuePair<string, object?>("result", missingCount == 0 ? "hit" : "partial"),
            new KeyValuePair<string, object?>("cache_hit", hitCount),
            new KeyValuePair<string, object?>("missing", missingCount));
    }

    public void RecordGeocoding(double durationMs, int statusCode, string result)
    {
        _geocodingDuration.Record(
            durationMs,
            new KeyValuePair<string, object?>("provider", "OpenMeteo"),
            new KeyValuePair<string, object?>("status_code", statusCode),
            new KeyValuePair<string, object?>("result", result));
    }

    public void RecordArchive(double durationMs, int statusCode, string result)
    {
        _archiveDuration.Record(
            durationMs,
            new KeyValuePair<string, object?>("provider", "OpenMeteo"),
            new KeyValuePair<string, object?>("status_code", statusCode),
            new KeyValuePair<string, object?>("result", result));
    }
}
