# Discovery

## Project Description

OtelDemo is a single-page, no-auth logging and OpenTelemetry demo. It uses Microsoft Aspire to orchestrate one backend API project, one Angular dashboard, one SQL Server container, and one Datadog Agent container. The user enters a ZIP code, we geocode it, fetches up to 50 years of historical weather from Open-Meteo when needed, persistently cache results, and surface four line charts plus a map in one dashboard.

## Ubiquitous Language

- AppHost: Aspire distributed application entry point
- Curate: Transform/validate observations and persist them
- External Weather API call: Outbound HTTP call traced with OpenTelemetry
- OTLP: OpenTelemetry Protocol export from services to Datadog Agent
- DataSet: Cached weather request context for a ZIP/location

## Applications

- Angular UI (single-page dashboard)
- Aspire Dashboard (orchestration/observability view)
- Backend API (single service for geocoding, weather fetch, curation, caching, and chart payloads)

## Modules

- UI Module
- Weather + Curation Module (Open-Meteo geocode and historical data + SQL cache)
- Observability Module (Aspire Dashboard and Datadog Agent config via mounted, persistent volume)
- Persistence Module (SQL Server)

## Tables

- DataSet
- RainFallData
- TemperatureData

## Features

1) Geocode and lookup by ZIP code
2) External API call telemetry + cache hit/miss telemetry
3) SQL cache-first retrieval with backfilled historical rows from Open-Meteo
4) Four chart payloads for:
   - High temperature by day-of-year (same date) over 50 years
   - Low temperature by day-of-year (same date) over 50 years
   - Total monthly rainfall in inches over 50 years
   - Total week-of-year rainfall in inches over 50 years
5) Map marker display for selected coordinates
6) Datadog Agent container with repository-mounted persistent config
7) Open-Meteo request plan:
   - Geocode ZIP using Open-Meteo geocoding endpoint
   - Pull up to 50 years of historical daily weather when cache is incomplete
   - Transform and cache highs/lows and precipitation buckets for charting

## Open-Meteo request details (research-backed)

- Geocoding endpoint:
  - `https://geocoding-api.open-meteo.com/v1/search`
  - Required parameter: `name={zip}` (postal code accepted as search string)
  - Helpful parameters:
    - `count=1` (single best match)
    - `countryCode=US`
    - `language=en`
    - `format=json`
  - Response includes `latitude`, `longitude`, `name`, `admin1`, `admin2`, `country_code`, `timezone`, etc.
- Historical endpoint:
  - `https://archive-api.open-meteo.com/v1/archive`
  - Required/important parameters:
    - `latitude`, `longitude`
    - `start_date=YYYY-MM-DD`
    - `end_date=YYYY-MM-DD`
    - `daily=temperature_2m_max,temperature_2m_min,precipitation_sum`
    - `timezone=auto` (required when `daily` is requested)
    - `temperature_unit=fahrenheit` (optional for direct °F values)
  - Historical data is available from 1940 onward in Open-Meteo docs; we only need at most the target date ± 50 years for this demo.
- Data interpretation:
  - `temperature_2m_max` = daily high
  - `temperature_2m_min` = daily low
  - `precipitation_sum` = daily precipitation total in millimeters (convert to inches: `in = mm * 0.0393701`)
- Aggregation strategy:
  - Query full needed date range once per location/date window per cache miss
  - For each record:
    - Build same day-of-year series for selected date across years
    - Build monthly total per year by summing precipitation days where month matches selected month
    - Build week-of-year total per year by summing precipitation days where ISO week matches selected week

## Rate limits and throttling design

- Open-Meteo public rate table (as currently documented) shows free limits:
  - Minutely: 600 calls/min
  - Hourly: 5,000 calls/hour
  - Daily: 10,000 calls/day
  - Monthly: 300,000 calls/month
- The docs also note 1 HTTP request can cost multiple “API call units” when long periods or many variables are requested.
  - Periods over 2 weeks can be counted as fractional/multiple API calls.
  - 2 weeks + 15 vars = 1.5 calls; 4 weeks + 15 vars = 3.0 calls (from official guidance).
- Because our design uses daily max/min/precip with a long date span, implement a throttler before external call dispatch:
  - Estimated cost function (rough): `units = (dateSpanDays / 14) * (selectedDailyVarCount / 10) * locationsCount`
  - Enforce quotas across:
    - minute + hour + day + month windows
    - rolling budget reservation in request pipeline
  - If quota insufficient:
    - delay request with backoff and retry after window reset, rather than immediate fail
    - surface telemetry event: `external.throttle` with deficit/time-to-retry
  - Retry policy:
    - on 429/429-style rate-limited errors, retry with exponential backoff + jitter
    - max bounded retries (for demo: 3 attempts total)
    - mark final failures in cache metadata for visibility
- Important planning note:
  - Open-Meteo pricing docs also indicate the historical API is not available on the older free "Standard" plan and requires at least Professional for that API class.
  - If we stay on free access, build a graceful fallback message and continue cache-only mode when API becomes unavailable for plan reasons.

## Requirements

- Use Aspire to orchestrate services/containers
- Export traces/metrics/logs to Datadog via Datadog Agent OTLP
- Provide a repository-mount config folder for Datadog as a persistent volume
- Export key logs/telemetry to Aspire Dashboard and Datadog.
- Geocode ZIP -> lat/long before weather lookup
- Cache-first approach: check SQL for existing dataset first, then fetch only missing years
- Store values in DataSet, RainFallData, TemperatureData
- Dashboard supports single route `/` with a ZIP search form, map, and 4 charts
- API usage must avoid unnecessary calls through cache:
  - If same ZIP + target date window is already cached, do no geocode/historical fetch.
  - For partial cache, fetch only missing historical rows (or missing years) and merge.

## Use Cases

- Local user opens the dashboard and enters a ZIP code.
- System geocodes ZIP, shows coordinates on map.
- System checks cache for location and historical scope.
- Missing rows trigger Open-Meteo calls and are persisted.
- System returns chart payloads and updates charts.
- Operator views Aspire Dashboard and Datadog logs/traces for every request path.

## Actors

- Demo operator
- Local user viewing dashboard

## URLs and Links

- Open-Meteo API docs: https://open-meteo.com/
- Datadog OTLP ingest docs: https://docs.datadoghq.com/

## Attachments

- Datadog Agent config folder (mounted via persistent volume) lives under repository config path (final path set in feature spec)

## Change Log

- Add discovery updates over time.
