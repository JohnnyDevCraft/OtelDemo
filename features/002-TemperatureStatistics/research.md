# Research: Temperature Statistics

## Feature Reference

- Feature ID: 002
- Feature Name: Temperature Statistics
- Spec: [spec.md](./spec.md)
- Current Status: In Design

## Topic 1: Open-Meteo ZIP/postal-code geocoding

### Findings

- Open-Meteo Geocoding exposes `https://geocoding-api.open-meteo.com/v1/search`.
- The required `name` parameter can be a location name or postal code.
- `count` can limit the number of returned matches.
- `countryCode` can filter results by ISO country code.
- The returned location object includes `name`, `latitude`, `longitude`, `timezone`, `country_code`, `country`, and administrative names such as `admin1`.

### Final Direction

Use Open-Meteo Geocoding with `name={zipCode}`, `count=1`, `language=en`, and `countryCode=US`. Feature 002 is intentionally scoped to United States ZIP codes.

Reference: https://open-meteo.com/en/docs/geocoding-api

## Topic 2: Open-Meteo historical high/low temperature data

### Findings

- Open-Meteo Historical Weather API exposes `/v1/archive`.
- The archive endpoint requires `latitude`, `longitude`, `start_date`, and `end_date`.
- Daily variables include maximum and minimum temperature at 2 meters.
- If daily variables are requested, `timezone` is required.
- `temperature_unit=fahrenheit` can be requested directly.
- Historical data is available far enough back for a 50-year comparison.

### Final Direction

Use the archive endpoint with:

```text
daily=temperature_2m_max,temperature_2m_min
temperature_unit=fahrenheit
timezone=auto
```

Reference: https://open-meteo.com/en/docs/historical-weather-api

## Topic 3: Request strategy for 50 same-day historical values

### Findings

- The archive endpoint accepts continuous date ranges.
- It does not appear to support a sparse list of exact dates in a single request.
- Requesting one day per year would create about 50 external archive calls for one user action.
- Requesting one continuous 50-year range creates a larger response but only one archive call.

### Final Direction

Call Open-Meteo only when missing observations exist. Request the smallest contiguous archive range that covers the missing target dates, then filter to the target month/day in the API before persistence and response shaping.

This keeps the external request count low while avoiding a full 50-year pull when only a subset of observations is missing.

## Topic 4: Rate limits and throttling

### Findings

- Open-Meteo provides no-key free access, but free/public APIs can still protect themselves with request limits.
- The design should not depend on making 50 rapid archive requests.
- A cache-first design substantially reduces repeated external calls.

### Final Direction

Feature 002 should include a lightweight outbound-call protection mechanism:

- Cache-first lookup before Open-Meteo calls.
- HTTP retry policy for transient failures through existing .NET HTTP resilience.
- Provider-specific logging for rate-limit responses.
- Optional simple per-provider throttle if implementation research finds concrete limits or observed `429` responses.
- Completed research confirms no in-app throttle is needed for Feature 002 because Open-Meteo free-use limits are high for this demo shape and the operator selected no in-app throttle/request lock.

## Topic 4C: Cache and external API logging

### Findings

- The operator wants explicit log entries when cache lookups find or do not find data.
- The operator wants explicit log entries when data is pulled from the external API.
- This applies to both location/geocoding data and temperature/archive data.

### Final Direction

Every cache lookup should log found/not-found status. Temperature observation lookups should include found and missing counts. Every Open-Meteo geocoding or archive call should log that the data is being pulled from the external API and include why the cache did not satisfy the request.

## Topic 4A: Temperature record reuse across datasets

### Findings

- The operator wants existing temperature values in SQL Server to be reusable for future datasets.
- If a new dataset needs the same resolved location and historical date, the API should use the existing value instead of immediately calling Open-Meteo.
- If some dates exist and others are missing, the API should combine reused records with newly fetched external records.

### Final Direction

Before calling Open-Meteo for archive data, query existing canonical temperature observations by resolved location and historical date. Reuse matching observations by associating them to the new dataset through dataset membership rows, then call Open-Meteo only for missing date values.

## Topic 4B: Geolocation reuse across datasets

### Findings

- The operator wants existing geolocation metadata to be queried before calling Open-Meteo Geocoding again.
- Geolocation metadata should be canonicalized into a `Location` table.
- If the ZIP code has already been resolved in a prior dataset, the API should associate the existing `Location` with the new dataset.
- Open-Meteo Geocoding should only be called when the ZIP code has no stored canonical `Location` metadata.

### Final Direction

Before Open-Meteo Geocoding, query the canonical `Location` table for existing ZIP-code geolocation metadata. When found, associate that `Location` with the new dataset and skip the geocoding API call.

## Topic 4D: Location uniqueness

### Findings

- Feature 002 is scoped to United States ZIP codes.
- The operator selected simple ZIP-code-based uniqueness.
- ZIP-code uniqueness keeps location cache behavior straightforward for the demo.

### Final Direction

Use ZIP code as the uniqueness boundary for canonical `Location` rows in Feature 002.

## Topic 4E: Temperature observation uniqueness

### Findings

- Temperature observations are canonical weather facts.
- The operator selected uniqueness by `LocationId + Date`.
- This supports one high/low record per resolved location and historical date.

### Final Direction

Use `LocationId + Date` as the uniqueness boundary for canonical `TemperatureObservation` rows.

## Topic 4F: Incomplete historical coverage

### Findings

- Open-Meteo may return fewer matching records than the requested 50-year target due to source-data availability.
- The operator selected a non-fatal response strategy.
- The API should log incomplete coverage and still return available observations.

### Final Direction

Return all available matching observations when fewer than 50 years are available. Include completeness metadata in the response and log a warning with expected and actual counts.

## Topic 4G: Historical year window

### Findings

- The operator wants the current year included when the selected month/day is today or earlier in the resolved location.
- If the selected month/day has not happened yet for the resolved location's current year, the workflow should use prior years.

### Final Direction

Include the current year when the selected month/day is today or earlier in the resolved location. Otherwise, use the 50 most recent prior years.

## Topic 4H: UI date behavior

### Findings

- The operator does not want the UI to expose a date picker or date override.
- The user-facing workflow always uses today's date for the resolved location.
- The API-level `forDate` override is still useful for deterministic demos/tests.

### Final Direction

The Angular UI should always omit `forDate` and let the API use today's date for the resolved location. Keep `forDate` as an API-only override for demos/tests.

## Topic 4I: ZIP validation

### Findings

- Feature 002 is scoped to United States ZIP codes.
- The operator selected 5-digit ZIP validation only.
- ZIP+4 support is out of scope for this feature.

### Final Direction

Validate ZIP codes as exactly five digits in both the UI and API.

## Topic 4J: ZIP validation location

### Findings

- The operator selected both client-side and API-side ZIP validation.
- Client-side validation avoids unnecessary requests.
- API-side validation remains authoritative.

### Final Direction

Validate ZIP codes client-side before calling the API and again in the API.

## Topic 5A: Map layout requirement

### Findings

- The operator wants a map included in Feature 002.
- The map should sit full width below the ZIP field and submit button.
- The map should display a marker for the resolved location.
- The page layout should be header with logo, ZIP field and submit button, full-width map with marker, then a two-column chart row.

### Final Direction

Feature 002 includes a full-width map with a marker for the resolved location. The map appears below the ZIP submit row and above the two temperature charts.

## Topic 5B: Map tooling

### Findings

- The map needs to be free for the demo.
- The operator selected Leaflet with OpenStreetMap tiles.
- This avoids introducing another API key for Feature 002.

### Final Direction

Use Leaflet with OpenStreetMap tiles for the full-width location map.

## Topic 8: API error shape

### Findings

- Feature 002 needs predictable API errors for validation, no-location, provider failure, and persistence failure paths.
- The operator selected ASP.NET Core `ProblemDetails`.

### Final Direction

Return ASP.NET Core `ProblemDetails` responses for backend API errors.

## Topic 8A: No-location-found response

### Findings

- The operator selected `404 ProblemDetails` for a valid ZIP code that cannot be geocoded.
- The UI should map this to a friendly no-location-found message.

### Final Direction

Return `404 ProblemDetails` when a valid ZIP code has no matching geocoding result.

## Topic 8B: Provider failure response

### Findings

- The operator selected `502 Bad Gateway ProblemDetails` for Open-Meteo provider failures.
- This distinguishes upstream/provider failure from app-internal failure.

### Final Direction

Return `502 Bad Gateway ProblemDetails` when Open-Meteo geocoding or archive calls fail due to provider errors.

## Topic 8C: Provider rate-limit response

### Findings

- The operator selected `429 Too Many Requests ProblemDetails` for Open-Meteo rate-limit responses.
- Logs should make it clear the rate limit came from Open-Meteo.

### Final Direction

Return `429 Too Many Requests ProblemDetails` when Open-Meteo returns a rate-limit response.

## Topic 8D: In-app throttling

### Findings

- The operator selected no in-app throttle or request lock for Feature 002.
- Cache-first behavior should reduce repeated external calls.
- The UI should disable submit while the request is in flight.

### Final Direction

Do not add an in-app Open-Meteo throttle or request lock for Feature 002. Rely on cache-first behavior and disable submit during loading.

## Topic 21: DataSet source summary

### Findings

- The operator wants `DataSet` to include source summary counts.
- This supports the logging and OpenTelemetry demo by making cache reuse versus external fetch behavior durable.

### Final Direction

Persist source summary counts on `DataSet`, including cache-reused temperature observation count, externally fetched temperature observation count, and missing observation count. Include a location source indicator so geolocation reuse versus Open-Meteo geocoding can be distinguished.

## Topic 22: Spec consistency corrections

### Findings

- `TemperatureObservation` uniqueness is based on `LocationId + Date`, so the model must include `LocationId`.
- Mixed cache/API results need source summary metadata rather than a single source value.
- Custom trip-time metrics need a named application meter registered with OpenTelemetry.
- Manual validation is the quality gate because automated tests are out of scope.

### Final Direction

Use `LocationId` on `TemperatureObservation`, return and persist source summary counts, register a named weather application meter for custom duration metrics, and record manual validation evidence in `results.md`.

## Topic 23: Open-Meteo geocoding contract completion

### Findings

- Official Open-Meteo Geocoding accepts `name`, `count`, `format`, `language`, `apikey`, and `countryCode`.
- The `name` search string can be a location name or postal code.
- `countryCode` filters results by ISO-3166-1 alpha2 country code.
- Successful JSON results can include `name`, `latitude`, `longitude`, `timezone`, `country_code`, `country`, `postcodes`, and `admin1` through `admin4`.
- Open-Meteo geocoding errors return JSON error payloads with HTTP `400`.

### Final Direction

Use `https://geocoding-api.open-meteo.com/v1/search?name={zipCode}&count=1&language=en&countryCode=US`. Map returned `admin1` to `State`, `name` to `LocationName`, and persist `timezone` on `Location`. Treat missing `results` as no-location-found and return `404 ProblemDetails`.

Reference: https://open-meteo.com/en/docs/geocoding-api

## Topic 24: Open-Meteo archive contract completion

### Findings

- Official Open-Meteo Historical Weather Archive uses `/v1/archive`.
- Required parameters include `latitude`, `longitude`, `start_date`, and `end_date`.
- `daily` accepts comma-separated daily variables.
- `temperature_2m_max` and `temperature_2m_min` are daily maximum/minimum air temperatures at 2 meters.
- If daily variables are requested, `timezone` is required.
- `temperature_unit=fahrenheit` converts temperature values to Fahrenheit.
- Historical archive data is available back to 1940, but some models have update delays, including ERA5/ERA5-Land daily data with roughly five days delay.
- Open-Meteo errors return JSON error payloads with HTTP `400`.

### Final Direction

Use `/v1/archive` with `daily=temperature_2m_max,temperature_2m_min`, `temperature_unit=fahrenheit`, and `timezone=auto` or the persisted `Location.Timezone`. Because recent daily data can lag, treat missing current-year/current-day observations as incomplete coverage, not provider failure.

Reference: https://open-meteo.com/en/docs/historical-weather-api

## Topic 25: Open-Meteo free-use limits and throttling

### Findings

- Open-Meteo free non-commercial usage allows less than 10,000 calls per day, 5,000 per hour, and 600 per minute.
- The demo's cache-first strategy and one archive call per missing contiguous range should stay comfortably below these limits.
- The operator selected no in-app throttle/request lock for Feature 002.

### Final Direction

Do not add an in-app throttle for Feature 002. Keep cache-first behavior, disable submit while loading, and map Open-Meteo rate-limit responses to `429 Too Many Requests ProblemDetails`.

Reference: https://open-meteo.com/en/terms

## Topic 26: Leaflet and OpenStreetMap tile requirements

### Findings

- Leaflet's quick start uses OpenStreetMap tiles through `L.tileLayer`.
- OpenStreetMap's tile policy requires the exact tile URL `https://tile.openstreetmap.org/{z}/{x}/{y}.png`.
- OpenStreetMap attribution must be clearly visible on the map and not hidden.
- Browser-based usage should allow a normal referrer header; avoid a restrictive referrer policy that blocks the tile request referrer.

### Final Direction

Use Leaflet with `https://tile.openstreetmap.org/{z}/{x}/{y}.png` and visible OpenStreetMap attribution. Do not hide attribution under UI overlays. Keep the map simple and demo-scoped.

References:

- https://leafletjs.com/examples/quick-start/
- https://operations.osmfoundation.org/policies/tiles/

## Topic 27: Chart.js and ng2-charts integration

### Findings

- `ng2-charts` provides a `baseChart` directive for chart types including line charts.
- Current `ng2-charts` setup uses `provideCharts(withDefaultRegisterables())` in Angular app configuration.
- Chart data can be provided through `data`, `datasets`, and `labels`.

### Final Direction

Use `ng2-charts` with Chart.js default registerables. Render the high and low temperature charts as separate line charts with years as labels and Fahrenheit values as series data.

Reference: https://valor-software.com/ng2-charts

## Topic 28: .NET custom metric wiring

### Findings

- .NET custom metrics use `System.Diagnostics.Metrics`.
- Microsoft recommends `IMeterFactory` for DI-aware apps.
- OpenTelemetry .NET uses explicit meter opt-in; custom meters must be added with `AddMeter`.
- Instrument names should follow lowercase dotted naming.

### Final Direction

Create a small metrics service using `IMeterFactory`, with a named meter such as `OtelDemo.Weather`. Register that meter with the ServiceDefaults metrics pipeline via `AddMeter("OtelDemo.Weather")`. Use stable lowercase dotted duration metric names documented in the spec.

References:

- https://learn.microsoft.com/en-us/dotnet/core/diagnostics/metrics-instrumentation
- https://github.com/open-telemetry/opentelemetry-dotnet/blob/main/docs/metrics/customizing-the-sdk/README.md

## Topic 29: Remaining research status

### Findings

- Open-Meteo geocoding, archive, and free-use limits have been confirmed.
- Leaflet/OpenStreetMap map requirements have been confirmed.
- Chart.js/ng2-charts integration direction has been confirmed.
- .NET custom metrics wiring has been confirmed.
- No additional external dependency research is currently outstanding for Feature 002.

### Final Direction

Feature 002 research is complete. Any future discoveries during implementation should be recorded as implementation notes or issues, not as pre-approval research blockers.

## Topic 9: Source visibility

### Findings

- Source details are useful for telemetry and debugging.
- The operator selected a cleaner UI that does not show cache/API source information.

### Final Direction

Keep source metadata in logs and API responses, but do not display cache/API source details in the Angular UI.

## Topic 10: Duration logging

### Findings

- This project is an observability demo.
- The operator wants backend logs to include timing/duration for cache checks and Open-Meteo calls.

### Final Direction

Include elapsed durations in backend logs for dataset cache checks, location cache checks, temperature observation cache checks, Open-Meteo geocoding calls, and Open-Meteo archive calls.

## Topic 11: Trip-time telemetry

### Findings

- The operator wants telemetry around trip times in addition to duration values in logs.
- Trip-time telemetry should make cache checks and external API calls visible in Aspire Dashboard and Datadog.

### Final Direction

Emit OpenTelemetry metrics for dataset cache check duration, location cache check duration, temperature observation cache check duration, Open-Meteo geocoding call duration, and Open-Meteo archive call duration. These trip-time metrics should be exported through the existing ServiceDefaults metrics pipeline to Aspire Dashboard and Datadog.

## Topic 12: Automated tests

### Findings

- The operator selected no automated tests for Feature 002.
- Validation should remain manual/runtime-focused.

### Final Direction

Do not add automated tests as part of Feature 002 implementation. Use manual validation through AppHost, API requests, database checks, Angular rendering, Aspire Dashboard, and Datadog.

## Topic 13: WebApi code organization

### Findings

- Feature 002 is a small demo feature.
- The operator selected simple top-level folders by concern instead of vertical feature folders.

### Final Direction

Organize WebApi implementation using top-level folders by concern, such as `Endpoints`, `Services`, `Data`, and `Clients`.

## Topic 14: Open-Meteo configuration

### Findings

- Open-Meteo does not require an API key for the planned endpoints.
- The operator selected hard-coded public base URLs for Feature 002.
- `.env.example` should not grow provider entries that do not require operator configuration.

### Final Direction

Hard-code the public Open-Meteo base URLs in the API client for Feature 002. Do not add Open-Meteo values to `.env.example`.

## Topic 15: API route

### Findings

- The proposed endpoint was `GET /api/temperature-statistics`.
- The operator selected `GET /api/weather/temperature-statistics`.
- This leaves room for future weather endpoints such as rainfall under the same route group.

### Final Direction

Use `GET /api/weather/temperature-statistics` for Feature 002.

## Topic 16: Angular API base URL

### Findings

- Feature 001 already established AppHost-provided runtime API base URL behavior for Angular.
- The operator selected that existing runtime configuration path.

### Final Direction

The Angular API client should call WebApi through the existing AppHost-provided runtime API base URL.

## Topic 17: Location details placement

### Findings

- The operator selected a location details card above the map.
- This keeps the map visually clean and supports mobile layout.

### Final Direction

Display resolved city, state, ZIP, latitude, and longitude in a card above the full-width map.

## Topic 18: Responsive chart layout

### Findings

- The operator selected stacked charts on mobile.
- Desktop and tablet layouts can keep the two-column chart row.

### Final Direction

Use a two-column chart layout on larger screens and stack the charts vertically on mobile.

## Topic 19: Initial UI state

### Findings

- The operator selected a branded prompt/empty state before the first ZIP search.
- This keeps the page useful before data has loaded.

### Final Direction

Show a branded prompt/empty state before the first ZIP search.

## Topic 20: Loading UI state

### Findings

- The operator selected a whole-results-area loading state.
- Feature 002 uses one primary request per ZIP search, so a single result loading state is simplest.

### Final Direction

Show a loading state across the whole results area during the temperature statistics request.

## Topic 5: Chart tooling

### Findings

- The feature requires free line charts in Angular.
- No chart library has been selected yet.

### Final Direction

Use Chart.js through `ng2-charts` because it is free, common, and sufficient for two simple line charts.

## Topic 6: Date basis

### Findings

- The user described the workflow as "if ran on June 25th" then fetch June 25 for the past 50 years.
- Backend and user/browser can be in different time zones.
- Open-Meteo geocoding returns a timezone for resolved locations.

### Final Direction

Use the resolved location's local date when `forDate` is not supplied, plus an optional `forDate` query parameter for deterministic demos and tests.

## Topic 7: SQL schema initialization

### Findings

- Feature 002 introduces persistent domain tables.
- The project is a local Aspire demo, but the schema should still be explicit and repeatable.
- Applying migrations at startup keeps the one-command AppHost experience intact.

### Final Direction

Use EF Core migrations for schema changes and apply pending migrations during WebApi startup.
