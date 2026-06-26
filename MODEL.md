# Data Model

## Purpose

Define the persisted schema used to catalog/curate weather observations.

## Entities (initial proposal)

1) WeatherObservation
- SourceProvider (string)
- Location (string)
- ObservedAtUtc (datetime2)
- TemperatureC (float)
- HumidityPercent (int)
- WindSpeedKph (float) (optional depending on provider)
- RawPayload (nvarchar(max) or json)

2) WeatherStatsDaily (materialized view / summary table)
- Location (string)
- DayUtc (date)
- AvgTemperatureC (float)
- MinTemperatureC (float)
- MaxTemperatureC (float)
- ObservationCount (int)

## DDL

(Will be finalized during the feature spec. Target: SQL Server.)

## Notes

- Prefer storing a minimal curated subset plus a raw payload for traceability.
- Add indexes on (Location, ObservedAtUtc).
