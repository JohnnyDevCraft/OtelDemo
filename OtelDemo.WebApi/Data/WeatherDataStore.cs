using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using OtelDemo.WebApi.Clients;
using OtelDemo.WebApi.Telemetry;

namespace OtelDemo.WebApi.Data;

internal sealed class WeatherDataStore(
    WeatherDataDbContext dbContext,
    WeatherMetrics metrics,
    ILogger<WeatherDataStore> logger)
{
    public async Task<Location?> FindLocationByZipCodeAsync(string zipCode, CancellationToken cancellationToken)
    {
        var stopwatch = Stopwatch.StartNew();
        logger.LogInformation("Location cache lookup started. ZipCode: {ZipCode}", zipCode);

        var location = await dbContext.Locations.SingleOrDefaultAsync(candidate => candidate.ZipCode == zipCode, cancellationToken);

        stopwatch.Stop();
        var result = location is null ? "not_found" : "found";
        metrics.RecordLocationCache(stopwatch.Elapsed.TotalMilliseconds, result, WeatherSource.Cache);

        logger.LogInformation(
            "Location cache lookup completed. ZipCode: {ZipCode}; Found: {Found}; DurationMs: {DurationMs}",
            zipCode,
            location is not null,
            stopwatch.Elapsed.TotalMilliseconds);

        return location;
    }

    public async Task<Location> CreateLocationAsync(GeocodedLocation geocodedLocation, CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;
        var location = new Location
        {
            LocationName = geocodedLocation.Name,
            State = geocodedLocation.State,
            ZipCode = geocodedLocation.ZipCode,
            Latitude = geocodedLocation.Latitude,
            Longitude = geocodedLocation.Longitude,
            Timezone = geocodedLocation.Timezone,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };

        dbContext.Locations.Add(location);
        await dbContext.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Canonical location persisted. LocationId: {LocationId}; ZipCode: {ZipCode}", location.LocationId, location.ZipCode);
        return location;
    }

    public async Task<WeatherDataSet?> FindCompleteDataSetAsync(
        string zipCode,
        int locationId,
        DateOnly forDate,
        int expectedCount,
        CancellationToken cancellationToken)
    {
        var stopwatch = Stopwatch.StartNew();
        logger.LogInformation("Dataset cache lookup started. ZipCode: {ZipCode}; LocationId: {LocationId}; ForDate: {ForDate}", zipCode, locationId, forDate);

        var candidates = await dbContext.DataSets
            .AsSplitQuery()
            .Include(dataSet => dataSet.Location)
            .Include(dataSet => dataSet.TemperatureObservations)
            .ThenInclude(membership => membership.TemperatureObservation)
            .Where(dataSet => dataSet.ZipCode == zipCode && dataSet.LocationId == locationId)
            .OrderByDescending(dataSet => dataSet.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        var dataSet = candidates.FirstOrDefault(candidate =>
            candidate.ForDate.Month == forDate.Month
            && candidate.ForDate.Day == forDate.Day
            && (candidate.TemperatureObservations.Count >= expectedCount
                || candidate.TemperatureObservations.Count + candidate.TemperatureMissingCount >= expectedCount));

        stopwatch.Stop();
        var result = dataSet is null ? "miss" : "hit";
        metrics.RecordDatasetCache(stopwatch.Elapsed.TotalMilliseconds, result);

        logger.LogInformation(
            "Dataset cache lookup completed. ZipCode: {ZipCode}; LocationId: {LocationId}; Found: {Found}; DataSetId: {DataSetId}; RecordCount: {RecordCount}; DurationMs: {DurationMs}",
            zipCode,
            locationId,
            dataSet is not null,
            dataSet?.DataSetId,
            dataSet?.TemperatureObservations.Count ?? 0,
            stopwatch.Elapsed.TotalMilliseconds);

        return dataSet;
    }

    public async Task<IReadOnlyDictionary<DateOnly, TemperatureObservation>> FindObservationsAsync(
        int locationId,
        IReadOnlyCollection<DateOnly> dates,
        CancellationToken cancellationToken)
    {
        var stopwatch = Stopwatch.StartNew();
        logger.LogInformation("Temperature observation cache lookup started. LocationId: {LocationId}; RequiredCount: {RequiredCount}", locationId, dates.Count);

        var observations = await dbContext.TemperatureObservations
            .Where(observation => observation.LocationId == locationId && dates.Contains(observation.Date))
            .ToListAsync(cancellationToken);

        var missingCount = dates.Count - observations.Count;
        stopwatch.Stop();
        metrics.RecordTemperatureCache(stopwatch.Elapsed.TotalMilliseconds, observations.Count, missingCount);

        logger.LogInformation(
            "Temperature observation cache lookup completed. LocationId: {LocationId}; FoundCount: {FoundCount}; MissingCount: {MissingCount}; DurationMs: {DurationMs}",
            locationId,
            observations.Count,
            missingCount,
            stopwatch.Elapsed.TotalMilliseconds);

        return observations.ToDictionary(observation => observation.Date);
    }

    public async Task<WeatherDataSet> CreateDataSetAsync(
        Location location,
        DateOnly forDate,
        string locationSource,
        IReadOnlyCollection<TemperatureObservation> cachedObservations,
        IReadOnlyCollection<ArchiveTemperature> externalTemperatures,
        int missingCount,
        CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;
        var dataSet = new WeatherDataSet
        {
            LocationId = location.LocationId,
            ZipCode = location.ZipCode,
            ForDate = forDate,
            LocationSource = locationSource,
            TemperatureCacheHitCount = cachedObservations.Count,
            TemperatureExternalFetchCount = externalTemperatures.Count,
            TemperatureMissingCount = missingCount,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };

        var externalObservations = externalTemperatures.Select(temperature => new TemperatureObservation
        {
            LocationId = location.LocationId,
            Date = temperature.Date,
            High = temperature.High,
            Low = temperature.Low,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        }).ToList();

        dbContext.DataSets.Add(dataSet);
        dbContext.TemperatureObservations.AddRange(externalObservations);
        await dbContext.SaveChangesAsync(cancellationToken);

        foreach (var observation in cachedObservations.Concat(externalObservations).OrderBy(observation => observation.Date))
        {
            dataSet.TemperatureObservations.Add(new DataSetTemperatureObservation
            {
                DataSetId = dataSet.DataSetId,
                TemperatureObservationId = observation.TemperatureObservationId
            });
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "Dataset persisted. DataSetId: {DataSetId}; LocationId: {LocationId}; CachedCount: {CachedCount}; ExternalCount: {ExternalCount}; MissingCount: {MissingCount}",
            dataSet.DataSetId,
            location.LocationId,
            dataSet.TemperatureCacheHitCount,
            dataSet.TemperatureExternalFetchCount,
            dataSet.TemperatureMissingCount);

        return await dbContext.DataSets
            .AsSplitQuery()
            .Include(candidate => candidate.Location)
            .Include(candidate => candidate.TemperatureObservations)
            .ThenInclude(membership => membership.TemperatureObservation)
            .SingleAsync(candidate => candidate.DataSetId == dataSet.DataSetId, cancellationToken);
    }
}
