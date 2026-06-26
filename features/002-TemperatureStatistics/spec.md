# Feature 002: Temperature Statistics

## Type

Feature

## Feature Name

**Temperature Statistics**

## Status

Approved

## Work Item

- Work Item Source: N/A
- Work Item ID: N/A
- Work Item Title: N/A
- Work Item Summary: No external work item yet.

## Overview

Enable the first real weather workflow in the demo. A user enters a ZIP code, the UI resolves and displays the matching city, state, latitude, and longitude, then renders 50 years of historical high and low temperatures for the same month/day as the selected run date.

For example, if the workflow runs for June 25, the backend should gather the historical high and low temperature for June 25 across the past 50 years, persist the resulting dataset, and return chart-ready data for two line charts:

- High temperatures year over year
- Low temperatures year over year

## Goals

- Add a ZIP-code-driven temperature statistics workflow.
- Resolve ZIP code to location data using Open-Meteo Geocoding.
- Display city, state, latitude, and longitude in the Angular UI.
- Retrieve historical daily maximum and minimum temperatures from Open-Meteo.
- Store the resolved location and temperature records in SQL Server.
- Reuse stored location and temperature data across datasets to reduce future external calls.
- Render two temperature line charts in the Angular UI.
- Add detailed backend logging throughout geocoding, cache checks, weather API calls, persistence, and response shaping.
- Preserve existing Aspire, ServiceDefaults, Scalar, SQL Server, Angular, and Datadog behavior from Feature 001.

## Non-Goals

- Rainfall statistics.
- Monthly rainfall charts.
- Weekly rainfall charts.
- Authentication or user accounts.
- Multi-page UI navigation.
- Production billing/subscription setup for Open-Meteo.
- Azure telemetry.

## Current State

Feature 001 is complete. The solution can run through Aspire with:

- ASP.NET Core WebApi
- Angular UI
- SQL Server `WeatherData`
- Datadog Agent
- Shared ServiceDefaults OpenTelemetry setup
- Scalar/OpenAPI

No weather domain schema, Open-Meteo client, or chart workflow exists yet.

## Target State

From the single Angular page:

1. User enters a ZIP code.
2. UI calls the WebApi temperature statistics endpoint.
3. WebApi logs the request and validates the ZIP code.
4. WebApi checks existing canonical `Location` rows for ZIP-code location metadata.
5. If existing location metadata is found, WebApi uses that location without calling Open-Meteo Geocoding.
6. If existing location metadata is not found, WebApi geocodes the ZIP code through Open-Meteo and stores the resolved location metadata as a canonical `Location`.
7. WebApi resolves the effective `forDate` from the location's timezone unless an API-only `forDate` override was provided.
8. WebApi checks SQL Server for a complete matching dataset.
9. If a complete matching dataset exists, WebApi returns it without calling Open-Meteo Archive.
10. WebApi checks existing canonical `TemperatureObservation` rows for the resolved location and requested historical dates.
11. WebApi associates any existing matching temperature observations with the new dataset.
12. WebApi requests only missing historical daily high/low temperatures from Open-Meteo.
13. WebApi stores missing temperature records and associates them with the new dataset.
14. WebApi returns location metadata and chart-ready temperature series.
15. UI updates the location panel, renders a full-width map marker, and renders high/low line charts.

## Scope and Constraints

- Feature 002 may add database schema needed for temperature statistics.
- Feature 002 may add backend services, clients, endpoints, DTOs, and persistence needed for temperature statistics.
- Feature 002 may update the existing Angular single page from coming-soon to the ZIP-code temperature statistics experience.
- Feature 002 must continue to use OpenTelemetry and structured logging through the existing ServiceDefaults pipeline.
- Feature 002 must not add authentication.
- Feature 002 must not add rainfall behavior.
- Feature 002 must not create additional API projects or UI projects.
- Feature 002 must not move observability out of Aspire Dashboard + Datadog.
- Feature 002 does not require Open-Meteo environment settings; public Open-Meteo base URLs may be hard-coded because no API key is required.
- Default date basis is the resolved location's local date, with an optional `forDate` override for deterministic demos/tests.
- ZIP code search is restricted to United States ZIP codes for Feature 002.
- SQL schema should use EF Core migrations, and the WebApi should apply migrations at application startup.
- Angular charts should use Chart.js through `ng2-charts`.
- Historical temperature retrieval should call Open-Meteo only when missing observations exist, request the smallest contiguous archive range that covers those missing dates, and filter to the target month/day on the backend.
- Existing canonical `Location` rows should be checked for ZIP-code geolocation metadata before calling Open-Meteo Geocoding; when found, associate the location with the new dataset.
- Existing temperature observations should be reused for new datasets when the resolved location and historical date already exist; datasets should reference canonical observations through membership rows instead of duplicating weather facts.
- Canonical `Location` uniqueness should be based on ZIP code only for Feature 002.
- Canonical `TemperatureObservation` uniqueness should be based on `LocationId + Date`.
- If fewer than 50 matching historical records are available, return available years and log a warning instead of failing the request.
- The 50-year window should include the current year when the selected month/day is today or earlier in the resolved location; otherwise use the 50 most recent prior years.
- If current-year daily data is not available yet from Open-Meteo, treat it as incomplete historical coverage rather than a request failure.
- The UI should not expose a date picker; the user-facing workflow always uses today's date for the resolved location.
- ZIP validation should allow only 5-digit United States ZIP codes.
- Backend API errors should return ASP.NET Core `ProblemDetails` responses.
- No-location-found for a valid ZIP should return `404` with `ProblemDetails`.
- Open-Meteo provider failures should return `502 Bad Gateway` with `ProblemDetails`.
- Open-Meteo rate-limit responses should return `429 Too Many Requests` with `ProblemDetails`.
- Feature 002 should not add an in-app Open-Meteo throttle or request lock; rely on cache-first behavior and disabling the submit button while loading.
- The UI should not display cache/API source details; source should remain in logs and API response metadata.
- Backend logs should include durations for cache checks and Open-Meteo calls.
- Backend telemetry should capture trip-time/duration measurements as OpenTelemetry metrics for cache checks and Open-Meteo calls, not only log text.
- Feature 002 will not add automated tests; validation will be manual/runtime-focused.
- WebApi implementation should use simple top-level folders by concern for this small demo.
- Open-Meteo public base URLs may be hard-coded in the API client for Feature 002; do not add Open-Meteo values to `.env.example`.
- Angular should call WebApi through the existing AppHost-provided runtime API base URL.
- `DataSet` should store source summary counts for reused versus externally fetched data.

## Proposed Data Model

### DataSet

- `DataSetId`
- `LocationId`
- `ZipCode`
- `ForDate`
- `LocationSource`
- `TemperatureCacheHitCount`
- `TemperatureExternalFetchCount`
- `TemperatureMissingCount`
- `CreatedAtUtc`
- `UpdatedAtUtc`

### Location

- `LocationId`
- `LocationName`
- `State`
- `ZipCode`
- `Latitude`
- `Longitude`
- `Timezone`
- `CreatedAtUtc`
- `UpdatedAtUtc`

### TemperatureObservation

- `TemperatureObservationId`
- `LocationId`
- `Date`
- `High`
- `Low`
- `CreatedAtUtc`
- `UpdatedAtUtc`

### DataSetTemperatureObservation

- `DataSetTemperatureObservationId`
- `DataSetId`
- `TemperatureObservationId`

## Cache and Reuse Strategy

Temperature data should be reusable across datasets:

- First check for a complete existing dataset for the ZIP code and requested `forDate` month/day.
- A complete matching dataset means same ZIP code, same resolved `LocationId`, same requested month/day basis, and enough associated observations to satisfy the expected year count or a persisted incomplete coverage result for the same request.
- If complete, return the dataset as a cache hit.
- If not complete, create or assemble a new dataset.
- Before calling Open-Meteo Geocoding, query canonical `Location` rows for the ZIP code.
- If matching location metadata exists, associate the `Location` with the new dataset.
- Only call Open-Meteo Geocoding when no existing `Location` has metadata for the ZIP code.
- Persist newly geocoded locations as canonical `Location` rows so future datasets can reuse them.
- For each required historical date, check whether temperature values already exist for the resolved location/date.
- If existing values are found, associate those canonical observations with the new dataset through membership rows.
- Only call Open-Meteo when missing observations exist.
- When Open-Meteo is needed, request the smallest contiguous archive date range that covers the missing observations, filter the returned daily series to the target month/day, and persist only missing observations.
- Persist newly fetched observations so future datasets can reuse them.

This means the feature should reduce repeated external calls even when a new `DataSet` row is created for a request.

## Proposed API Shape

### `GET /api/weather/temperature-statistics`

Query parameters:

- `zipCode`: required 5-digit United States ZIP code.
- `forDate`: optional ISO date used for deterministic demos/tests; defaults to the current date when omitted.
- UI calls should omit `forDate`; the override is API-only for deterministic demos/tests.

Response shape:

- `location`
- `zipCode`
- `forDate`
- `latitude`
- `longitude`
- `sourceSummary`
- `highs`
- `lows`
- `isComplete`
- `expectedYearCount`
- `actualYearCount`

Example response concept:

```json
{
  "location": {
    "name": "Nashville",
    "state": "Tennessee",
    "zipCode": "37201",
    "latitude": 36.1659,
    "longitude": -86.7844
  },
  "forDate": "2026-06-25",
  "sourceSummary": {
    "locationSource": "Cache",
    "temperatureCacheHitCount": 50,
    "temperatureExternalFetchCount": 0,
    "temperatureMissingCount": 0
  },
  "isComplete": true,
  "expectedYearCount": 50,
  "actualYearCount": 50,
  "highs": [
    { "year": 1977, "date": "1977-06-25", "value": 91.2 }
  ],
  "lows": [
    { "year": 1977, "date": "1977-06-25", "value": 70.1 }
  ]
}
```

## Proposed Open-Meteo Usage

### Geocoding

Use Open-Meteo Geocoding:

```text
https://geocoding-api.open-meteo.com/v1/search?name={zipCode}&count=1&language=en&countryCode=US
```

Expected location fields:

- `name`
- `latitude`
- `longitude`
- `admin1`
- `country_code`
- `timezone`
- `postcodes`

### Historical temperature data

Use Open-Meteo Historical Weather Archive:

```text
https://archive-api.open-meteo.com/v1/archive?latitude={lat}&longitude={lon}&start_date={start}&end_date={end}&daily=temperature_2m_max,temperature_2m_min&temperature_unit=fahrenheit&timezone=auto
```

Preferred implementation direction:

- Request the smallest contiguous historical range that covers missing target dates.
- Filter the returned daily series to the selected month/day on the backend.
- Persist only missing matching daily records.

Reason:

- This avoids 50 separate external API calls for one user request.
- The payload is larger than the exact sparse result set, but smaller than always requesting the full 50-year range when only a subset is missing.
- This is simpler and less rate-limit-prone than one request per year.

## Logging Requirements

Backend logging should be structured and intentionally verbose because this application is an OpenTelemetry demo.

Log these events at minimum:

- Temperature statistics request received.
- ZIP code validation started/completed/failed.
- Cache lookup started.
- Cache hit with dataset ID and record count.
- Cache miss with ZIP code and target day.
- Existing geolocation lookup started/completed.
- Existing geolocation cache found/not-found result.
- Existing geolocation lookup duration.
- Existing geolocation lookup trip-time metric.
- Existing canonical geolocation metadata associated with new dataset.
- Temperature reuse lookup started/completed.
- Existing temperature-observation cache found/not-found result with found/missing counts.
- Temperature reuse lookup duration.
- Temperature reuse lookup trip-time metric.
- Existing temperature observations associated into a new dataset.
- Missing temperature record count identified before external API call.
- Open-Meteo geocoding request started.
- Open-Meteo geocoding external API pull started because cache did not contain location data.
- Open-Meteo geocoding request completed.
- Open-Meteo geocoding request duration.
- Open-Meteo geocoding trip-time metric.
- Geocoding failed or returned no match.
- Historical weather request started.
- Open-Meteo historical weather external API pull started because cache did not contain all required temperature observations.
- Historical weather request completed.
- Open-Meteo historical weather request duration.
- Open-Meteo historical weather trip-time metric.
- Historical weather response filtered to matching day-of-year records.
- Historical weather coverage incomplete warning when fewer than 50 matching records are available.
- Dataset persistence started/completed.
- Temperature records persistence started/completed.
- Response shaped for UI.
- External API rate-limit or transient-failure handling activated.
- Open-Meteo rate-limit response detected and mapped to `429 ProblemDetails`.
- DataSet source summary persisted with location source, cache-hit count, external-fetch count, and missing count.

Do not log secrets or full connection strings.

## Telemetry Requirements

- Emit logs, traces, and metrics through existing ServiceDefaults.
- External Open-Meteo calls should be visible in distributed traces.
- Database cache checks should be visible in logs and traces.
- Cache hits and cache misses should be distinguishable in logs.
- Every cache lookup should log whether data was found.
- Every external Open-Meteo pull should log that data is being retrieved from the external API and why the cache did not satisfy the request.
- Cache and Open-Meteo logs should include elapsed duration where practical.
- Cache and Open-Meteo operations should emit trip-time telemetry through OpenTelemetry metrics.
- Custom weather metrics should be registered with the OpenTelemetry metrics pipeline so they export to Aspire Dashboard and Datadog.
- Metric names should be stable and documented:
  - `weather.dataset_cache.duration_ms`
  - `weather.location_cache.duration_ms`
  - `weather.temperature_cache.duration_ms`
  - `weather.open_meteo.geocoding.duration_ms`
  - `weather.open_meteo.archive.duration_ms`
- Useful metric attributes include `result`, `source`, `provider`, `cache_hit`, and `status_code` where applicable.
- Reused geolocation metadata and externally geocoded metadata should be distinguishable in logs.
- Reused temperature values and externally fetched temperature values should be distinguishable in logs.
- External API failures should include enough context to diagnose the provider, endpoint category, status code, and retry outcome.

## UI Requirements

- Replace the coming-soon content with a single-page temperature statistics experience.
- Provide one ZIP code input and one submit action.
- Validate ZIP input as exactly five digits.
- Validate ZIP code client-side before calling the API, and validate again in the API.
- Show loading, success, empty, and error states.
- Before the first ZIP search, show a branded prompt/empty state.
- During a search, show a loading state across the whole results area.
- Disable the submit button while a temperature statistics request is in flight.
- After success, show:
  - City name
  - State name
  - ZIP code
  - Latitude
  - Longitude
- Render two line charts:
  - High temperatures year over year for the selected day-of-year
  - Low temperatures year over year for the selected day-of-year
- Stack the temperature charts vertically on mobile.
- Render a full-width map with a marker for the resolved location below the ZIP input row.
- Use Leaflet with OpenStreetMap tiles for the map.
- Keep OpenStreetMap attribution visible on the map.
- Use this required layout:
  - Row 1: Header with project logo.
  - Row 2: ZIP code field and submit button.
  - Row 3: Location details card.
  - Row 4: Full-width map with marker for the resolved location.
  - Row 5: Two columns for the high temperature chart and low temperature chart.
- Use free chart tooling.
- Use Chart.js through `ng2-charts`.
- Preserve the project visual direction from `ThemeDesign/`.
- Keep the page no-auth and demo-friendly.
- Do not show cache/source/debug details in the user-facing UI.

## User Stories

### Story 1: Resolve ZIP code location

As a user, I want to enter a ZIP code and see the resolved location details so I know which location the statistics represent.

- Happy path: Valid ZIP code returns city, state, latitude, and longitude.
- Happy path: Valid ZIP code displays a map marker at the resolved latitude/longitude.
- Empty state: Unknown ZIP code returns a friendly no-location-found message.
- API response: unknown valid ZIP returns `404 ProblemDetails`.
- Failure: Geocoding API failure returns a friendly error and logs the provider failure.
- Failure response: API returns `ProblemDetails`.
- Logging: Location cache found/not-found and external geocoding pull are logged.

### Story 2: View 50 years of high temperatures

As a user, I want to see historical high temperatures for the same day-of-year so I can compare that date across years.

- Happy path: Chart renders one point per available year.
- Failure: Missing or incomplete weather data is logged and represented clearly.
- Failure response: API returns `ProblemDetails` for true failures.
- Partial path: Fewer than 50 years returns available points and logs a warning.
- Logging: Temperature observation cache found/missing counts and external archive pull are logged.

### Story 3: View 50 years of low temperatures

As a user, I want to see historical low temperatures for the same day-of-year so I can compare overnight/low trends across years.

- Happy path: Chart renders one point per available year.
- Failure: Missing or incomplete weather data is logged and represented clearly.
- Failure response: API returns `ProblemDetails` for true failures.
- Partial path: Fewer than 50 years returns available points and logs a warning.
- Logging: Temperature observation cache found/missing counts and external archive pull are logged.

### Story 4: Reuse cached datasets

As an operator, I want repeated requests for the same ZIP code and day-of-year to use SQL Server data instead of repeating external API calls.

- Happy path: Second request uses cache and logs a cache hit.
- Failure: Cache lookup failure is logged and returns a clear API error.
- Logging: Dataset cache lookup logs whether data was found.

### Story 5: Reuse temperature records across datasets

As an operator, I want new datasets to reuse already stored temperature records so that new dataset assembly avoids unnecessary external API calls.

- Happy path: Existing location/date temperature values are reused for the new dataset.
- Partial path: Missing values are fetched from Open-Meteo while existing values are reused.
- Failure: Reuse lookup failure is logged and returns a clear API error.
- Logging: Temperature cache lookup logs found and missing counts.

### Story 6: Reuse location metadata across datasets

As an operator, I want new datasets to reuse existing ZIP-code geolocation data so repeated ZIP-code requests avoid unnecessary geocoding calls.

- Happy path: Existing canonical `Location` metadata is associated with the new dataset.
- Fallback path: Missing location metadata is fetched from Open-Meteo Geocoding.
- Failure: Location reuse lookup failure is logged and returns a clear API error.
- Logging: Location cache lookup logs found/not-found, and external geocoding pulls log that the data came from Open-Meteo.

## Plan

### Phase 1: Persistence foundation

Build the SQL-backed domain foundation for reusable location and temperature data.

Implementation focus:

- Add EF Core to the WebApi project.
- Add canonical persistence models for `Location` and `TemperatureObservation`.
- Add dataset models that represent a user/request-shaped data collection.
- Add uniqueness constraints for reusable cache behavior.
- Add EF Core migration and startup migration execution.

Exit criteria:

- WebApi can create/update the Feature 002 schema in SQL Server during startup.
- Schema supports canonical location reuse by ZIP code.
- Schema supports canonical temperature observation reuse by `LocationId + Date`.
- Schema supports dataset membership without duplicating weather facts.

### Phase 2: Backend cache and provider integration

Build the backend services that resolve locations, find reusable data, call Open-Meteo only when necessary, and record observability signals.

Implementation focus:

- Add Open-Meteo geocoding client.
- Add Open-Meteo historical archive client.
- Add cache/reuse services for dataset, location, and temperature observation lookups.
- Add source summary tracking for cache hits, external fetches, and missing records.
- Add structured logging for found/not-found cache outcomes and external API pulls.
- Add OpenTelemetry metrics for cache and Open-Meteo trip times.

Exit criteria:

- Backend can resolve a valid ZIP from cache or Open-Meteo.
- Backend can assemble a 50-year temperature dataset from cached observations plus missing external observations.
- Logs identify cache hits, cache misses, external pulls, durations, and source counts.
- Metrics capture trip times for cache checks and Open-Meteo calls.

### Phase 3: API endpoint and response shaping

Expose the temperature statistics workflow through the WebApi.

Implementation focus:

- Add `GET /api/weather/temperature-statistics`.
- Validate 5-digit ZIP codes.
- Support API-only `forDate` override.
- Default to today's date for the resolved location when `forDate` is omitted.
- Return location metadata, chart-ready high/low series, completeness metadata, and source metadata.
- Return `ProblemDetails` for invalid ZIP, no-location-found, provider failure, and provider rate-limit cases.
- Surface endpoint in Scalar/OpenAPI.

Exit criteria:

- Endpoint returns chart-ready temperature data for a valid ZIP.
- Endpoint returns `404 ProblemDetails` when geocoding finds no matching location.
- Endpoint returns `502 ProblemDetails` for provider failures.
- Endpoint returns `429 ProblemDetails` for provider rate limits.
- Scalar shows the endpoint and contracts.

### Phase 4: Angular temperature statistics UI

Replace the coming-soon shell with the interactive temperature statistics page.

Implementation focus:

- Add Angular API client using the existing AppHost-provided runtime API base URL.
- Add client-side 5-digit ZIP validation.
- Add branded initial empty state.
- Add whole-results-area loading state.
- Disable submit while loading.
- Add location details card.
- Add Leaflet/OpenStreetMap full-width map with marker.
- Add Chart.js/ng2-charts high and low temperature line charts.
- Keep source/cache/debug details hidden from the user-facing UI.
- Preserve ThemeDesign visual direction and project logo.

Exit criteria:

- User can enter a 5-digit ZIP and submit.
- UI shows location details, map marker, high chart, and low chart.
- UI shows friendly validation, empty, loading, and error states.
- Charts render as two columns on larger screens and stack on mobile.

### Final Phase: Manual runtime validation

Validate the complete Feature 002 flow through Aspire, SQL Server, Angular, Aspire Dashboard, and Datadog.

Implementation focus:

- Run the full AppHost stack.
- Exercise first request for a ZIP/date.
- Exercise repeat request for same ZIP/date.
- Inspect SQL persistence.
- Inspect logs and metrics in Aspire Dashboard and Datadog.
- Confirm UI behavior on desktop and mobile widths.

Exit criteria:

- First request performs needed Open-Meteo calls and persists reusable data.
- Repeated request uses cached dataset and/or reusable canonical records where applicable.
- Logs show found/not-found cache checks and external API pulls.
- Metrics show trip times for cache checks and Open-Meteo calls.
- SQL Server contains `Location`, `DataSet`, `TemperatureObservation`, and membership records.
- Angular renders the complete layout correctly.

## Initial Tasks

### Phase 1: Persistence foundation

- [ ] Add EF Core SQL Server packages to WebApi.
- [ ] Add `WeatherDataDbContext`.
- [ ] Add `Location` entity.
- [ ] Add `DataSet` entity.
- [ ] Add `TemperatureObservation` entity.
- [ ] Add `DataSetTemperatureObservation` membership entity.
- [ ] Configure `Location` unique index on `ZipCode`.
- [ ] Configure `TemperatureObservation` unique index on `LocationId + Date`.
- [ ] Configure `DataSet` relationships to `Location` and temperature membership rows.
- [ ] Add `LocationSource`, `TemperatureCacheHitCount`, `TemperatureExternalFetchCount`, and `TemperatureMissingCount` to `DataSet`.
- [ ] Register DbContext using the Aspire-provided `WeatherData` connection string.
- [ ] Add Feature 002 EF Core migration.
- [ ] Apply pending EF Core migrations during WebApi startup.
- [ ] Add startup logs around migration execution.

### Phase 2: Backend cache and provider integration

- [ ] Add Open-Meteo geocoding response contracts.
- [ ] Add Open-Meteo archive response contracts.
- [ ] Add Open-Meteo geocoding client with hard-coded public base URL.
- [ ] Add Open-Meteo archive client with hard-coded public base URL.
- [ ] Add dataset cache lookup service.
- [ ] Add canonical location lookup/create service.
- [ ] Add canonical temperature observation lookup/create service.
- [ ] Add historical date-window calculation service.
- [ ] Add response series shaping service.
- [ ] Add source summary calculation for reused, externally fetched, and missing observations.
- [ ] Add structured logs for dataset cache found/not-found.
- [ ] Add structured logs for location cache found/not-found.
- [ ] Add structured logs for temperature observation found/missing counts.
- [ ] Add structured logs when geocoding data is pulled from Open-Meteo.
- [ ] Add structured logs when archive data is pulled from Open-Meteo.
- [ ] Add duration logs for cache checks and Open-Meteo calls.
- [ ] Add named weather application `Meter`.
- [ ] Register the weather `Meter` with the OpenTelemetry metrics pipeline.
- [ ] Add OpenTelemetry metrics for dataset cache check trip time.
- [ ] Add OpenTelemetry metrics for location cache check trip time.
- [ ] Add OpenTelemetry metrics for temperature observation cache check trip time.
- [ ] Add OpenTelemetry metrics for Open-Meteo geocoding trip time.
- [ ] Add OpenTelemetry metrics for Open-Meteo archive trip time.

### Phase 3: API endpoint and response shaping

- [ ] Add request contract for temperature statistics query.
- [ ] Add response contracts for location, temperature series points, completeness metadata, and source metadata.
- [ ] Add `GET /api/weather/temperature-statistics` endpoint.
- [ ] Add API-side 5-digit ZIP validation.
- [ ] Add API-only `forDate` override handling.
- [ ] Resolve default date from the resolved location's local date.
- [ ] Calculate 50-year date window, including current year when applicable.
- [ ] Treat missing current-year daily data as incomplete coverage, not provider failure.
- [ ] Implement complete dataset cache-hit response path.
- [ ] Implement location cache reuse path.
- [ ] Implement Open-Meteo geocoding fallback path.
- [ ] Implement temperature observation reuse path.
- [ ] Implement Open-Meteo archive fallback path only when missing observations exist.
- [ ] Request the smallest contiguous Open-Meteo archive range covering missing observations.
- [ ] Persist only missing observations from the Open-Meteo archive response.
- [ ] Persist `DataSet` source summary counts.
- [ ] Return available years with completeness metadata when fewer than 50 observations exist.
- [ ] Return `400 ProblemDetails` for invalid ZIP input.
- [ ] Return `404 ProblemDetails` for no-location-found.
- [ ] Return `502 ProblemDetails` for Open-Meteo provider failures.
- [ ] Return `429 ProblemDetails` for Open-Meteo rate-limit responses.
- [ ] Ensure endpoint appears in Scalar/OpenAPI.

### Phase 4: Angular temperature statistics UI

- [ ] Add Angular temperature statistics API client.
- [ ] Use existing AppHost runtime API base URL.
- [ ] Add client-side 5-digit ZIP validation.
- [ ] Replace coming-soon content with Feature 002 layout.
- [ ] Add header row with project logo.
- [ ] Add ZIP field and submit button row.
- [ ] Add branded initial empty state.
- [ ] Add whole-results-area loading state.
- [ ] Disable submit while request is in flight.
- [ ] Add friendly invalid ZIP validation message.
- [ ] Add friendly no-location-found error message.
- [ ] Add friendly provider/rate-limit error message.
- [ ] Add location details card above the map.
- [ ] Add Leaflet and OpenStreetMap map integration.
- [ ] Add full-width map with marker at resolved latitude/longitude.
- [ ] Keep OpenStreetMap tile attribution visible.
- [ ] Add Chart.js/ng2-charts integration.
- [ ] Add high temperature line chart.
- [ ] Add low temperature line chart.
- [ ] Add responsive chart behavior: two columns on larger screens, stacked on mobile.
- [ ] Hide source/cache/debug metadata from the user-facing UI.
- [ ] Preserve ThemeDesign styling and project logo usage.

### Final Phase: Manual runtime validation

- [ ] Run `dotnet run --project OtelDemo.AppHost`.
- [ ] Confirm AppHost starts WebApi, Angular, SQL Server, and Datadog Agent.
- [ ] Confirm EF Core migrations apply at WebApi startup.
- [ ] Confirm Scalar shows `GET /api/weather/temperature-statistics`.
- [ ] Call API with a valid 5-digit ZIP and confirm success response.
- [ ] Confirm first request logs cache not-found outcomes and Open-Meteo pulls.
- [ ] Confirm first request persists `Location`, `DataSet`, `TemperatureObservation`, and membership rows.
- [ ] Repeat same ZIP request and confirm cache/reuse behavior.
- [ ] Confirm repeated request avoids unnecessary Open-Meteo calls.
- [ ] Confirm DataSet source summary counts are persisted.
- [ ] Confirm incomplete coverage response includes completeness metadata when applicable.
- [ ] Confirm invalid ZIP returns `400 ProblemDetails`.
- [ ] Confirm valid ZIP with no location returns `404 ProblemDetails`.
- [ ] Confirm provider failure returns `502 ProblemDetails` when practical to simulate.
- [ ] Confirm provider rate-limit mapping returns `429 ProblemDetails` when practical to simulate.
- [ ] Confirm logs appear in Aspire Dashboard.
- [ ] Confirm logs appear in Datadog.
- [ ] Confirm trip-time metrics appear in Aspire Dashboard.
- [ ] Confirm trip-time metrics appear in Datadog.
- [ ] Confirm Angular renders header, ZIP row, location card, map, and both charts.
- [ ] Confirm charts stack vertically on mobile width.
- [ ] Record manual validation evidence in `results.md`.
- [ ] Stop AppHost and clean up any leftover child processes or containers.
## Clarification Decisions

- Default date basis: use the resolved location's local date when `forDate` is not supplied.
- Deterministic override: support optional `forDate` query parameter for demos/tests.
- ZIP-code scope: restrict Feature 002 geocoding to United States ZIP codes.
- SQL initialization: use EF Core migrations and apply pending migrations at WebApi startup.
- Chart tooling: use Chart.js through `ng2-charts`.
- Open-Meteo request strategy: call Open-Meteo only when missing observations exist; request the smallest contiguous archive range covering the missing target dates; filter locally to the target month/day; persist only missing observations.
- Geolocation cache strategy: query canonical `Location` rows for ZIP-code location metadata before Open-Meteo Geocoding; associate existing locations with new datasets when available.
- Temperature cache strategy: reuse existing canonical temperature observations for matching location/date values in new datasets; associate them through dataset membership before calling Open-Meteo for missing dates only.
- Temperature persistence model: separate canonical observations from dataset membership; do not physically duplicate weather facts for every dataset.
- Location persistence model: separate canonical locations from datasets; do not physically duplicate geolocation facts for every dataset.
- Location uniqueness: ZIP code only.
- Temperature observation uniqueness: `LocationId + Date`.
- Incomplete historical coverage: return available years and log a warning when fewer than 50 records are available.
- Year window: include the current year when the selected month/day is today or earlier in the resolved location; otherwise use prior years.
- Current-year availability: missing current-year daily data is incomplete coverage, not a provider failure.
- UI date behavior: no date picker; UI always uses today's date for the resolved location. `forDate` remains API-only.
- ZIP validation: exactly five digits.
- ZIP validation location: both client-side and API-side.
- No-location-found response: `404 ProblemDetails`.
- Provider failure response: `502 Bad Gateway ProblemDetails`.
- Provider rate-limit response: `429 Too Many Requests ProblemDetails`.
- In-app throttling: none for Feature 002; rely on cache-first behavior and UI submit disabling.
- UI layout: header with logo, ZIP submit row, full-width map with marker, and two-column chart row.
- Map tooling: Leaflet with OpenStreetMap tiles.
- API error shape: ASP.NET Core `ProblemDetails`.
- UI source visibility: hide cache/API source details from the UI; keep source in logs and API response metadata.
- Duration logging: include elapsed duration for cache checks and Open-Meteo calls.
- Trip-time telemetry: emit OpenTelemetry metrics around cache checks and Open-Meteo calls.
- Automated tests: none for Feature 002; use manual/runtime validation.
- WebApi organization: simple top-level folders by concern such as `Endpoints`, `Services`, `Data`, and `Clients`.
- Open-Meteo configuration: hard-code public base URLs in the API client; no `.env.example` entries for Open-Meteo in Feature 002.
- API endpoint: `GET /api/weather/temperature-statistics`.
- Angular API base URL: use the existing AppHost-provided runtime API base URL.
- Location details placement: card above the map.
- Responsive chart behavior: two columns on larger screens; stacked vertically on mobile.
- Initial state: branded prompt/empty state before the first ZIP search.
- Loading state: whole results area loading state during request.
- DataSet source summary: persist `LocationSource`, cache-reused temperature observation count, externally fetched temperature observation count, and missing observation count.
- Weather metrics: register a named application meter and emit documented duration metrics for cache checks and Open-Meteo calls.
- Manual validation evidence: record completed manual validation in `results.md`.

## Open Clarifications

- None.

## Acceptance Criteria

- [ ] A user can enter a ZIP code in the Angular UI.
- [ ] The UI displays resolved city, state, latitude, and longitude.
- [ ] The UI displays a full-width map with a marker for the resolved location.
- [ ] The API retrieves 50 years of historical highs and lows for the selected day-of-year.
- [ ] If fewer than 50 observations are available, the API returns available years with completeness metadata and logs a warning.
- [ ] Temperature data is persisted to SQL Server.
- [ ] DataSet source summary counts are persisted.
- [ ] Repeated requests for the same ZIP code and day-of-year use cached data.
- [ ] New datasets reuse existing canonical temperature observations before making Open-Meteo calls.
- [ ] New datasets reuse existing canonical `Location` metadata before making Open-Meteo Geocoding calls.
- [ ] UI renders one line chart for highs and one line chart for lows.
- [ ] Backend logs show request, cache, geocode, weather API, persistence, and response-shaping events.
- [ ] Backend logs explicitly state when cached data is found or not found.
- [ ] Backend logs explicitly state when data is pulled from Open-Meteo.
- [ ] Backend logs include durations for cache checks and Open-Meteo calls.
- [ ] Backend telemetry includes trip-time metrics for cache checks and Open-Meteo calls.
- [ ] Logs are visible in Aspire Dashboard and Datadog.
- [ ] No authentication is added.
- [ ] Rainfall behavior is not implemented in this feature.
