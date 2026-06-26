using System;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using OtelDemo.WebApi.Data;

#nullable disable

namespace OtelDemo.WebApi.Migrations;

[DbContext(typeof(WeatherDataDbContext))]
public partial class WeatherDataDbContextModelSnapshot : ModelSnapshot
{
    protected override void BuildModel(ModelBuilder modelBuilder)
    {
        modelBuilder
            .HasAnnotation("ProductVersion", "10.0.9")
            .HasAnnotation("Relational:MaxIdentifierLength", 128);

        SqlServerModelBuilderExtensions.UseIdentityColumns(modelBuilder);

        modelBuilder.Entity("OtelDemo.WebApi.Data.DataSetTemperatureObservation", b =>
        {
            b.Property<int>("DataSetTemperatureObservationId")
                .ValueGeneratedOnAdd()
                .HasColumnType("int");

            SqlServerPropertyBuilderExtensions.UseIdentityColumn(b.Property<int>("DataSetTemperatureObservationId"));

            b.Property<int>("DataSetId").HasColumnType("int");
            b.Property<int>("TemperatureObservationId").HasColumnType("int");

            b.HasKey("DataSetTemperatureObservationId");
            b.HasIndex("DataSetId", "TemperatureObservationId").IsUnique();
            b.HasIndex("TemperatureObservationId");
            b.ToTable("DataSetTemperatureObservations");
        });

        modelBuilder.Entity("OtelDemo.WebApi.Data.Location", b =>
        {
            b.Property<int>("LocationId")
                .ValueGeneratedOnAdd()
                .HasColumnType("int");

            SqlServerPropertyBuilderExtensions.UseIdentityColumn(b.Property<int>("LocationId"));

            b.Property<DateTimeOffset>("CreatedAtUtc").HasColumnType("datetimeoffset");
            b.Property<double>("Latitude").HasColumnType("float");
            b.Property<string>("LocationName").IsRequired().HasMaxLength(200).HasColumnType("nvarchar(200)");
            b.Property<double>("Longitude").HasColumnType("float");
            b.Property<string>("State").IsRequired().HasMaxLength(120).HasColumnType("nvarchar(120)");
            b.Property<string>("Timezone").IsRequired().HasMaxLength(120).HasColumnType("nvarchar(120)");
            b.Property<DateTimeOffset>("UpdatedAtUtc").HasColumnType("datetimeoffset");
            b.Property<string>("ZipCode").IsRequired().HasMaxLength(5).HasColumnType("nvarchar(5)");

            b.HasKey("LocationId");
            b.HasIndex("ZipCode").IsUnique();
            b.ToTable("Locations");
        });

        modelBuilder.Entity("OtelDemo.WebApi.Data.TemperatureObservation", b =>
        {
            b.Property<int>("TemperatureObservationId")
                .ValueGeneratedOnAdd()
                .HasColumnType("int");

            SqlServerPropertyBuilderExtensions.UseIdentityColumn(b.Property<int>("TemperatureObservationId"));

            b.Property<DateTimeOffset>("CreatedAtUtc").HasColumnType("datetimeoffset");
            b.Property<DateOnly>("Date").HasColumnType("date");
            b.Property<decimal>("High").HasPrecision(6, 2).HasColumnType("decimal(6,2)");
            b.Property<int>("LocationId").HasColumnType("int");
            b.Property<decimal>("Low").HasPrecision(6, 2).HasColumnType("decimal(6,2)");
            b.Property<DateTimeOffset>("UpdatedAtUtc").HasColumnType("datetimeoffset");

            b.HasKey("TemperatureObservationId");
            b.HasIndex("LocationId", "Date").IsUnique();
            b.ToTable("TemperatureObservations");
        });

        modelBuilder.Entity("OtelDemo.WebApi.Data.WeatherDataSet", b =>
        {
            b.Property<int>("DataSetId")
                .ValueGeneratedOnAdd()
                .HasColumnType("int");

            SqlServerPropertyBuilderExtensions.UseIdentityColumn(b.Property<int>("DataSetId"));

            b.Property<DateTimeOffset>("CreatedAtUtc").HasColumnType("datetimeoffset");
            b.Property<DateOnly>("ForDate").HasColumnType("date");
            b.Property<int>("LocationId").HasColumnType("int");
            b.Property<string>("LocationSource").IsRequired().HasMaxLength(40).HasColumnType("nvarchar(40)");
            b.Property<int>("TemperatureCacheHitCount").HasColumnType("int");
            b.Property<int>("TemperatureExternalFetchCount").HasColumnType("int");
            b.Property<int>("TemperatureMissingCount").HasColumnType("int");
            b.Property<DateTimeOffset>("UpdatedAtUtc").HasColumnType("datetimeoffset");
            b.Property<string>("ZipCode").IsRequired().HasMaxLength(5).HasColumnType("nvarchar(5)");

            b.HasKey("DataSetId");
            b.HasIndex("LocationId", "ZipCode", "ForDate");
            b.ToTable("DataSets");
        });

        modelBuilder.Entity("OtelDemo.WebApi.Data.DataSetTemperatureObservation", b =>
        {
            b.HasOne("OtelDemo.WebApi.Data.WeatherDataSet", "DataSet")
                .WithMany("TemperatureObservations")
                .HasForeignKey("DataSetId")
                .OnDelete(DeleteBehavior.Cascade)
                .IsRequired();

            b.HasOne("OtelDemo.WebApi.Data.TemperatureObservation", "TemperatureObservation")
                .WithMany("DataSets")
                .HasForeignKey("TemperatureObservationId")
                .OnDelete(DeleteBehavior.Restrict)
                .IsRequired();

            b.Navigation("DataSet");
            b.Navigation("TemperatureObservation");
        });

        modelBuilder.Entity("OtelDemo.WebApi.Data.TemperatureObservation", b =>
        {
            b.HasOne("OtelDemo.WebApi.Data.Location", "Location")
                .WithMany("TemperatureObservations")
                .HasForeignKey("LocationId")
                .OnDelete(DeleteBehavior.Restrict)
                .IsRequired();

            b.Navigation("Location");
        });

        modelBuilder.Entity("OtelDemo.WebApi.Data.WeatherDataSet", b =>
        {
            b.HasOne("OtelDemo.WebApi.Data.Location", "Location")
                .WithMany("DataSets")
                .HasForeignKey("LocationId")
                .OnDelete(DeleteBehavior.Restrict)
                .IsRequired();

            b.Navigation("Location");
        });

        modelBuilder.Entity("OtelDemo.WebApi.Data.Location", b =>
        {
            b.Navigation("DataSets");
            b.Navigation("TemperatureObservations");
        });

        modelBuilder.Entity("OtelDemo.WebApi.Data.TemperatureObservation", b =>
        {
            b.Navigation("DataSets");
        });

        modelBuilder.Entity("OtelDemo.WebApi.Data.WeatherDataSet", b =>
        {
            b.Navigation("TemperatureObservations");
        });
    }
}
