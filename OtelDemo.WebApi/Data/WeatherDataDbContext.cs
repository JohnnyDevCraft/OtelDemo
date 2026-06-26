using Microsoft.EntityFrameworkCore;

namespace OtelDemo.WebApi.Data;

internal sealed class WeatherDataDbContext(DbContextOptions<WeatherDataDbContext> options) : DbContext(options)
{
    public DbSet<Location> Locations => Set<Location>();

    public DbSet<WeatherDataSet> DataSets => Set<WeatherDataSet>();

    public DbSet<TemperatureObservation> TemperatureObservations => Set<TemperatureObservation>();

    public DbSet<DataSetTemperatureObservation> DataSetTemperatureObservations => Set<DataSetTemperatureObservation>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Location>(entity =>
        {
            entity.ToTable("Locations");
            entity.HasKey(location => location.LocationId);
            entity.Property(location => location.LocationName).HasMaxLength(200).IsRequired();
            entity.Property(location => location.State).HasMaxLength(120).IsRequired();
            entity.Property(location => location.ZipCode).HasMaxLength(5).IsRequired();
            entity.Property(location => location.Timezone).HasMaxLength(120).IsRequired();
            entity.HasIndex(location => location.ZipCode).IsUnique();
        });

        modelBuilder.Entity<WeatherDataSet>(entity =>
        {
            entity.ToTable("DataSets");
            entity.HasKey(dataSet => dataSet.DataSetId);
            entity.Property(dataSet => dataSet.ZipCode).HasMaxLength(5).IsRequired();
            entity.Property(dataSet => dataSet.LocationSource).HasMaxLength(40).IsRequired();
            entity.HasIndex(dataSet => new { dataSet.LocationId, dataSet.ZipCode, dataSet.ForDate });
            entity.HasOne(dataSet => dataSet.Location)
                .WithMany(location => location.DataSets)
                .HasForeignKey(dataSet => dataSet.LocationId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<TemperatureObservation>(entity =>
        {
            entity.ToTable("TemperatureObservations");
            entity.HasKey(observation => observation.TemperatureObservationId);
            entity.Property(observation => observation.High).HasPrecision(6, 2);
            entity.Property(observation => observation.Low).HasPrecision(6, 2);
            entity.HasIndex(observation => new { observation.LocationId, observation.Date }).IsUnique();
            entity.HasOne(observation => observation.Location)
                .WithMany(location => location.TemperatureObservations)
                .HasForeignKey(observation => observation.LocationId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<DataSetTemperatureObservation>(entity =>
        {
            entity.ToTable("DataSetTemperatureObservations");
            entity.HasKey(membership => membership.DataSetTemperatureObservationId);
            entity.HasIndex(membership => new { membership.DataSetId, membership.TemperatureObservationId }).IsUnique();
            entity.HasOne(membership => membership.DataSet)
                .WithMany(dataSet => dataSet.TemperatureObservations)
                .HasForeignKey(membership => membership.DataSetId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(membership => membership.TemperatureObservation)
                .WithMany(observation => observation.DataSets)
                .HasForeignKey(membership => membership.TemperatureObservationId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
