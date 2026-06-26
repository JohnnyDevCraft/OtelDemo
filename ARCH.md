# Architecture

## Purpose

Track architecture and major decisions.

## Selected Architecture

- Primary Architecture: Aspire distributed application with an AppHost orchestrating:
  - Weather Stats API service (ASP.NET Core)
  - Curator/Catalog service (ASP.NET Core)
  - SQL Server container
  - Datadog Agent container (OTLP receiver + config volume)
  - Angular UI (served by a service or static hosting container)

- Supporting Architecture:
  - OpenTelemetry instrumentation in services
  - OTLP export to Datadog Agent
  - Aspire dashboard for orchestration visibility

## Modules or Layers

1) AppHost (Aspire)
- Responsible for service/connection wiring and container lifetimes

2) Weather API module
- Calls external Weather API
- Emits telemetry around external calls (spans + metrics)

3) Catalog/Curate module
- Receives observations (direct call or internal message)
- Transforms/validates and persists to SQL Server

4) UI module (Angular)
- Displays stats + chart
- Calls internal backend endpoints

5) Observability module
- Datadog Agent with volume-mounted config folder

## Integration Notes

- External systems:
  - Weather provider API (key optionally via env var)
  - Datadog Agent OTLP ingestion endpoints
- Async processing:
  - Initial version can be synchronous (API triggers ingest) to keep demo simple
  - Later: add background jobs if needed
- Data boundaries:
  - External API → Weather Stats service → Curator service → SQL Server

## Notes / Tradeoffs

- Keep the first demo minimal and reliable.
- Prefer one “happy path” ingest flow plus clear error telemetry.
