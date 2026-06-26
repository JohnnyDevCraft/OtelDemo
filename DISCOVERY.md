# Discovery

## Project Description

OtelDemo is a small orchestration + observability demo. It uses Microsoft Aspire to orchestrate multiple containers and services (including Datadog Agent and SQL Server). It instruments the demo with OpenTelemetry so traces/metrics/logs are exported to Datadog via the Agent. A Weather statistics workflow fetches data from an external Weather API and displays curated statistics in a lightweight Angular UI.

## Ubiquitous Language

- AppHost: Aspire distributed application entry point
- Curate: Transform/validate observations and persist them
- External Weather API call: Outbound HTTP call traced with OpenTelemetry
- OTLP: OpenTelemetry Protocol export from services to Datadog Agent

## Applications

- Angular UI (dashboard)
- Aspire Dashboard (orchestration/observability view)
- Backend services (Weather fetch + Curator + API)

## Modules

- UI Module
- Weather Fetch Module (external API client)
- Curator/Catalog Module (persistence)
- Observability Module (Datadog Agent config via volume)
- Persistence Module (SQL Server)

## Tables

- WeatherObservation
- WeatherStatsDaily

## Features

1) Telemetry-enabled weather ingestion pipeline
2) External API call telemetry (spans and log correlation)
3) SQL Server catalog & curated stats
4) Angular UI with stats + chart
5) Aspire orchestration demo (Datadog Agent container + config folder volume)

## Requirements

- Use Aspire to orchestrate services/containers
- Export OpenTelemetry traces/metrics/logs to Datadog via Datadog Agent (OTLP)
- Provide a config folder inside the solution mounted into the Datadog Agent container via volume
- Telemetry around external Weather API call (trace/span + duration + errors)
- Persist curated data into SQL Server (via Docker container)
- UI displays at least two stats and one chart

## Use Cases

- Demo attendee runs the app locally and observes:
  - Aspire dashboard showing services
  - Outbound weather call traces
  - Datadog Agent receiving OTLP telemetry
  - Weather chart updated from persisted data

## Actors

- Demo operator
- Local user viewing dashboard

## URLs and Links

- Aspire docs: https://hermes-agent.nousresearch.com/docs (and local Aspire docs)
- Datadog OTLP ingest docs: https://docs.datadoghq.com/

## Attachments

- Datadog Agent config folder (mounted via volume) lives under repository config folder (final path set in feature spec)

## Change Log

- Add discovery updates over time.
