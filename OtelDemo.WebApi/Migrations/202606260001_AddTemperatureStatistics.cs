using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using OtelDemo.WebApi.Data;

#nullable disable

namespace OtelDemo.WebApi.Migrations;

[DbContext(typeof(WeatherDataDbContext))]
[Migration("202606260001_AddTemperatureStatistics")]
public partial class AddTemperatureStatistics : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Locations",
            columns: table => new
            {
                LocationId = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                LocationName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                State = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                ZipCode = table.Column<string>(type: "nvarchar(5)", maxLength: 5, nullable: false),
                Latitude = table.Column<double>(type: "float", nullable: false),
                Longitude = table.Column<double>(type: "float", nullable: false),
                Timezone = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Locations", x => x.LocationId);
            });

        migrationBuilder.CreateTable(
            name: "DataSets",
            columns: table => new
            {
                DataSetId = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                LocationId = table.Column<int>(type: "int", nullable: false),
                ZipCode = table.Column<string>(type: "nvarchar(5)", maxLength: 5, nullable: false),
                ForDate = table.Column<DateOnly>(type: "date", nullable: false),
                LocationSource = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                TemperatureCacheHitCount = table.Column<int>(type: "int", nullable: false),
                TemperatureExternalFetchCount = table.Column<int>(type: "int", nullable: false),
                TemperatureMissingCount = table.Column<int>(type: "int", nullable: false),
                CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_DataSets", x => x.DataSetId);
                table.ForeignKey(
                    name: "FK_DataSets_Locations_LocationId",
                    column: x => x.LocationId,
                    principalTable: "Locations",
                    principalColumn: "LocationId",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "TemperatureObservations",
            columns: table => new
            {
                TemperatureObservationId = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                LocationId = table.Column<int>(type: "int", nullable: false),
                Date = table.Column<DateOnly>(type: "date", nullable: false),
                High = table.Column<decimal>(type: "decimal(6,2)", precision: 6, scale: 2, nullable: false),
                Low = table.Column<decimal>(type: "decimal(6,2)", precision: 6, scale: 2, nullable: false),
                CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_TemperatureObservations", x => x.TemperatureObservationId);
                table.ForeignKey(
                    name: "FK_TemperatureObservations_Locations_LocationId",
                    column: x => x.LocationId,
                    principalTable: "Locations",
                    principalColumn: "LocationId",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "DataSetTemperatureObservations",
            columns: table => new
            {
                DataSetTemperatureObservationId = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                DataSetId = table.Column<int>(type: "int", nullable: false),
                TemperatureObservationId = table.Column<int>(type: "int", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_DataSetTemperatureObservations", x => x.DataSetTemperatureObservationId);
                table.ForeignKey(
                    name: "FK_DataSetTemperatureObservations_DataSets_DataSetId",
                    column: x => x.DataSetId,
                    principalTable: "DataSets",
                    principalColumn: "DataSetId",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_DataSetTemperatureObservations_TemperatureObservations_TemperatureObservationId",
                    column: x => x.TemperatureObservationId,
                    principalTable: "TemperatureObservations",
                    principalColumn: "TemperatureObservationId",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_DataSets_LocationId_ZipCode_ForDate",
            table: "DataSets",
            columns: new[] { "LocationId", "ZipCode", "ForDate" });

        migrationBuilder.CreateIndex(
            name: "IX_DataSetTemperatureObservations_DataSetId_TemperatureObservationId",
            table: "DataSetTemperatureObservations",
            columns: new[] { "DataSetId", "TemperatureObservationId" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_DataSetTemperatureObservations_TemperatureObservationId",
            table: "DataSetTemperatureObservations",
            column: "TemperatureObservationId");

        migrationBuilder.CreateIndex(
            name: "IX_Locations_ZipCode",
            table: "Locations",
            column: "ZipCode",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_TemperatureObservations_LocationId_Date",
            table: "TemperatureObservations",
            columns: new[] { "LocationId", "Date" },
            unique: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "DataSetTemperatureObservations");
        migrationBuilder.DropTable(name: "DataSets");
        migrationBuilder.DropTable(name: "TemperatureObservations");
        migrationBuilder.DropTable(name: "Locations");
    }
}
