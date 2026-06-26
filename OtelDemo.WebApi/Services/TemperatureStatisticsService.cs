using OtelDemo.WebApi.Clients;
using OtelDemo.WebApi.Contracts;
using OtelDemo.WebApi.Data;

namespace OtelDemo.WebApi.Services;

internal sealed class TemperatureStatisticsService(
    WeatherDataStore dataStore,
    OpenMeteoClient openMeteoClient,
    ILogger<TemperatureStatisticsService> logger)
{
    private const int TargetYearCount = 50;

    public async Task<TemperatureStatisticsResponse> GetAsync(
        string zipCode,
        DateOnly? forDateOverride,
        CancellationToken cancellationToken)
    {
        logger.LogInformation("Temperature statistics request received. ZipCode: {ZipCode}; ForDateOverride: {ForDateOverride}", zipCode, forDateOverride);
        ValidateZipCode(zipCode);

        var location = await dataStore.FindLocationByZipCodeAsync(zipCode, cancellationToken);
        var locationSource = WeatherSource.Cache;

        if (location is null)
        {
            var geocodedLocation = await openMeteoClient.GeocodeAsync(zipCode, cancellationToken);
            if (geocodedLocation is null)
            {
                throw new LocationNotFoundException(zipCode);
            }

            location = await dataStore.CreateLocationAsync(geocodedLocation, cancellationToken);
            locationSource = WeatherSource.OpenMeteo;
        }

        var forDate = forDateOverride ?? ResolveLocationToday(location);
        var requiredDates = BuildRequiredDates(forDate);
        logger.LogInformation(
            "Temperature statistics effective date resolved. ZipCode: {ZipCode}; LocationId: {LocationId}; ForDate: {ForDate}; ExpectedYearCount: {ExpectedYearCount}",
            zipCode,
            location.LocationId,
            forDate,
            requiredDates.Count);

        var cachedDataSet = await dataStore.FindCompleteDataSetAsync(zipCode, location.LocationId, forDate, requiredDates.Count, cancellationToken);
        if (cachedDataSet is not null)
        {
            logger.LogInformation("Complete dataset cache hit. DataSetId: {DataSetId}; ZipCode: {ZipCode}", cachedDataSet.DataSetId, zipCode);
            return ToResponse(cachedDataSet, WeatherSource.DataSetCache, cachedDataSet.TemperatureObservations.Count, 0, cachedDataSet.TemperatureMissingCount, requiredDates.Count);
        }

        logger.LogInformation("Complete dataset cache miss. ZipCode: {ZipCode}; LocationId: {LocationId}; ForDate: {ForDate}", zipCode, location.LocationId, forDate);
        var existingObservationsByDate = await dataStore.FindObservationsAsync(location.LocationId, requiredDates, cancellationToken);
        var missingDates = requiredDates.Where(date => !existingObservationsByDate.ContainsKey(date)).ToList();
        var externalTemperatures = new List<ArchiveTemperature>();

        if (missingDates.Count > 0)
        {
            var startDate = missingDates.Min();
            var endDate = missingDates.Max();
            var missingDateSet = missingDates.ToHashSet();
            var archiveTemperatures = await openMeteoClient.GetArchiveAsync(location, startDate, endDate, cancellationToken);

            externalTemperatures = archiveTemperatures
                .Where(temperature => missingDateSet.Contains(temperature.Date))
                .OrderBy(temperature => temperature.Date)
                .ToList();

            logger.LogInformation(
                "Open-Meteo archive response filtered. LocationId: {LocationId}; MissingDateCount: {MissingDateCount}; ExternalMatchCount: {ExternalMatchCount}",
                location.LocationId,
                missingDates.Count,
                externalTemperatures.Count);
        }

        var resolvedDateSet = existingObservationsByDate.Keys.Concat(externalTemperatures.Select(temperature => temperature.Date)).ToHashSet();
        var missingCount = requiredDates.Count(date => !resolvedDateSet.Contains(date));

        if (missingCount > 0)
        {
            logger.LogWarning(
                "Historical weather coverage incomplete. LocationId: {LocationId}; ExpectedYearCount: {ExpectedYearCount}; ActualYearCount: {ActualYearCount}; MissingCount: {MissingCount}",
                location.LocationId,
                requiredDates.Count,
                requiredDates.Count - missingCount,
                missingCount);
        }

        var dataSet = await dataStore.CreateDataSetAsync(
            location,
            forDate,
            locationSource,
            existingObservationsByDate.Values.ToList(),
            externalTemperatures,
            missingCount,
            cancellationToken);

        return ToResponse(
            dataSet,
            locationSource,
            existingObservationsByDate.Count,
            externalTemperatures.Count,
            missingCount,
            requiredDates.Count);
    }

    private static void ValidateZipCode(string zipCode)
    {
        if (zipCode.Length != 5 || zipCode.Any(character => !char.IsDigit(character)))
        {
            throw new InvalidZipCodeException(zipCode);
        }
    }

    private static DateOnly ResolveLocationToday(Location location)
    {
        try
        {
            var timeZone = TimeZoneInfo.FindSystemTimeZoneById(location.Timezone);
            var localTime = TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, timeZone);
            return DateOnly.FromDateTime(localTime.DateTime);
        }
        catch (TimeZoneNotFoundException)
        {
            return DateOnly.FromDateTime(DateTimeOffset.UtcNow.UtcDateTime);
        }
        catch (InvalidTimeZoneException)
        {
            return DateOnly.FromDateTime(DateTimeOffset.UtcNow.UtcDateTime);
        }
    }

    private static IReadOnlyList<DateOnly> BuildRequiredDates(DateOnly forDate)
    {
        var dates = new List<DateOnly>(TargetYearCount);
        var startYear = forDate.Year - TargetYearCount + 1;

        for (var year = startYear; year <= forDate.Year; year++)
        {
            if (DateOnly.TryParse($"{year:D4}-{forDate.Month:D2}-{forDate.Day:D2}", out var date))
            {
                dates.Add(date);
            }
        }

        return dates;
    }

    private static TemperatureStatisticsResponse ToResponse(
        WeatherDataSet dataSet,
        string locationSource,
        int temperatureCacheHitCount,
        int temperatureExternalFetchCount,
        int temperatureMissingCount,
        int expectedYearCount)
    {
        var observations = dataSet.TemperatureObservations
            .Select(membership => membership.TemperatureObservation)
            .OrderBy(observation => observation.Date)
            .ToList();

        return new TemperatureStatisticsResponse(
            new LocationResponse(
                dataSet.Location.LocationName,
                dataSet.Location.State,
                dataSet.Location.ZipCode,
                dataSet.Location.Latitude,
                dataSet.Location.Longitude),
            dataSet.ZipCode,
            dataSet.ForDate,
            new SourceSummaryResponse(locationSource, temperatureCacheHitCount, temperatureExternalFetchCount, temperatureMissingCount),
            observations.Select(observation => new TemperatureSeriesPointResponse(observation.Date.Year, observation.Date, observation.High)).ToList(),
            observations.Select(observation => new TemperatureSeriesPointResponse(observation.Date.Year, observation.Date, observation.Low)).ToList(),
            temperatureMissingCount == 0 && observations.Count >= expectedYearCount,
            expectedYearCount,
            observations.Count);
    }
}

internal sealed class InvalidZipCodeException(string zipCode) : Exception($"ZIP code '{zipCode}' is invalid. Use exactly five digits.");

internal sealed class LocationNotFoundException(string zipCode) : Exception($"No location was found for ZIP code '{zipCode}'.");
