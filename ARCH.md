# Architecture

## Purpose

Track architecture and major decisions.

## Selected Architecture

- Primary Architecture: Aspire distributed application with an AppHost orchestrating:
  - One ASP.NET Core API service (geocoding, historical-weather fetch, aggregation, curation, and telemetry)
  - SQL Server container
  - Datadog Agent container (OTLP receiver + config-volume folder mounted as persistent volume)
  - Angular UI service (single public page)

- Supporting Architecture:
  - OpenTelemetry instrumentation in services
  - OTLP export to Aspire Dashboard and Datadog Agent
  - Aspire dashboard for orchestration visibility

## Modules or Layers

1) AppHost (Aspire)
- Responsible for service/connection wiring and container lifetimes

2) Weather and aggregation module
- Resolves ZIP code to lat/long using Open-Meteo Geocoding
- Calls Open-Meteo archive data for historical temperatures and precipitation
- Computes:
  - Highs/lows for day-of-year for the selected date across up to 50 years
  - Monthly total rainfall for selected date's month across 50 years
  - Week-of-year total rainfall for selected date's week across 50 years
- Emits rich telemetry around external calls, calculations, and misses/hits

3) Cache and curation module
- Checks SQL Server for an existing `DataSet` and related chart rows
- Fetches missing years from Open-Meteo when data is incomplete
- Persists all response-derived rows into `DataSet`, `RainFallData`, and `TemperatureData`

4) UI module (Angular)
- Displays map for resolved coordinates, input form, and all chart cards
- Calls one set of internal endpoints returning ready-to-chart payloads

5) Observability module
- Datadog Agent with versioned repository-mounted config folder (project-scoped persistent volume)

## Integration Notes

- External systems:
  - Open-Meteo Geocoding and Archive Weather APIs
  - Datadog Agent OTLP ingestion endpoints
- Async processing:
  - Initial version can be synchronous (API triggers ingest) to keep demo simple
  - Later: add background jobs if needed
- Data boundaries:
  - External API → Single API service → SQL Server

## Notes / Tradeoffs

- Keep the first demo minimal and reliable.
- Prefer one “happy path” ingest flow plus clear error telemetry.
