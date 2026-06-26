# Data Model

## Purpose

Define SQL Server tables for the historical-weather cache and chart-ready aggregates.

## Entities

### DataSet

- `DataSetId` (`int`, primary key)
- `LocationName` (`nvarchar(200)`, not null)
- `ZipCode` (`varchar(10)`, not null)
- `Latitude` (`decimal(10,7)`, not null)
- `Longitude` (`decimal(10,7)`, not null)
- `ForDate` (`date`, not null)
- `CreatedUtc` (`datetime2(3)`, not null)
- `UpdatedUtc` (`datetime2(3)`, not null)

Uniqueness: `(ZipCode, ForDate)` for cache lookup.

### RainFallData

- `RainFallDataId` (`int`, primary key)
- `Date` (`date`, not null)
- `AmountInInches` (`decimal(9,4)`, not null)
- `DataSetId` (`int`, not null, FK -> DataSet)

### TemperatureData

- `TemperatureDataId` (`int`, primary key)
- `Date` (`date`, not null)
- `High` (`decimal(6,2)`, not null)
- `Low` (`decimal(6,2)`, not null)
- `DataSetId` (`int`, not null, FK -> DataSet)

## Recommended indexes

- `IX_DataSet_Zip_ForDate (ZipCode, ForDate)` include lat/long, name
- `IX_RainFallData_DataSet_Date (DataSetId, Date)`
- `IX_TemperatureData_DataSet_Date (DataSetId, Date)`

## Notes

- Store temperatures in °F for display convenience, or keep canonical °C plus view conversion; document whichever is chosen in API contracts.
- Rainfall is stored directly as inches to match chart requirements.
- Keep only curated rows for demo scope to reduce payload size.
