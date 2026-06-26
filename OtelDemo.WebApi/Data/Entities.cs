namespace OtelDemo.WebApi.Data;

internal sealed class Location
{
    public int LocationId { get; set; }

    public string LocationName { get; set; } = string.Empty;

    public string State { get; set; } = string.Empty;

    public string ZipCode { get; set; } = string.Empty;

    public double Latitude { get; set; }

    public double Longitude { get; set; }

    public string Timezone { get; set; } = "UTC";

    public DateTimeOffset CreatedAtUtc { get; set; }

    public DateTimeOffset UpdatedAtUtc { get; set; }

    public ICollection<WeatherDataSet> DataSets { get; } = new List<WeatherDataSet>();

    public ICollection<TemperatureObservation> TemperatureObservations { get; } = new List<TemperatureObservation>();
}

internal sealed class WeatherDataSet
{
    public int DataSetId { get; set; }

    public int LocationId { get; set; }

    public Location Location { get; set; } = null!;

    public string ZipCode { get; set; } = string.Empty;

    public DateOnly ForDate { get; set; }

    public string LocationSource { get; set; } = WeatherSource.Cache;

    public int TemperatureCacheHitCount { get; set; }

    public int TemperatureExternalFetchCount { get; set; }

    public int TemperatureMissingCount { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; }

    public DateTimeOffset UpdatedAtUtc { get; set; }

    public ICollection<DataSetTemperatureObservation> TemperatureObservations { get; } = new List<DataSetTemperatureObservation>();
}

internal sealed class TemperatureObservation
{
    public int TemperatureObservationId { get; set; }

    public int LocationId { get; set; }

    public Location Location { get; set; } = null!;

    public DateOnly Date { get; set; }

    public decimal High { get; set; }

    public decimal Low { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; }

    public DateTimeOffset UpdatedAtUtc { get; set; }

    public ICollection<DataSetTemperatureObservation> DataSets { get; } = new List<DataSetTemperatureObservation>();
}

internal sealed class DataSetTemperatureObservation
{
    public int DataSetTemperatureObservationId { get; set; }

    public int DataSetId { get; set; }

    public WeatherDataSet DataSet { get; set; } = null!;

    public int TemperatureObservationId { get; set; }

    public TemperatureObservation TemperatureObservation { get; set; } = null!;
}

internal static class WeatherSource
{
    public const string Cache = "Cache";
    public const string OpenMeteo = "OpenMeteo";
    public const string DataSetCache = "DataSetCache";
}
