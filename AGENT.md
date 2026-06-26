# AGENT.md

## Project Context

- Active Mode: `DevCraft`
- Project Name: `OtelDemo`
- Primary Goal: Showcase OpenTelemetry and logging through a single-page, single-API demo where users enter a ZIP code and view 50-year historical weather analytics (temperature and rainfall) from Open-Meteo, with SQL Server caching and Aspire Dashboard + Datadog observability.
- Current Status: Feature 001 done; Feature 002 Temperature Statistics is implemented and awaiting manual runtime validation.
- Branching Model: Simple Branching
- Master Branch: `master` (or `main`; set during repo init)

## Languages and Frameworks

- Languages: C# (.NET)
- Frameworks: ASP.NET Core, OpenTelemetry, Aspire (AppHost + single API + Angular UI)
- UI: Angular (simple dashboard with charts)
- Data: SQL Server (Docker)

## Architecture

- Selected Architecture: Aspire distributed application (AppHost orchestrates one ASP.NET API, one Angular UI, SQL Server, and one Datadog Agent container)
- Supporting Architecture: OpenTelemetry SDK + instrumentation libraries; Aspire Dashboard and Datadog Agent as OTLP targets.

## Tools

- Aspire AppHost + service defaults
- OpenTelemetry (tracing, metrics, logging correlation)
- Datadog Agent (OTLP ingestion)
- Docker Compose-like orchestration via Aspire

## Work Management

- Work Item Store: feature specs under `./features/*/spec.md` (DevCraft)
- Work Item Tooling: none yet (filesystem-based)

## Collaboration

- Number of Contributors: 1 (Johnathon + Jarvis)
- Shared Repository Purpose: Local demo app for orchestration + observability

## Project Setup Notes

- Who Will Use It: Johnathon + household demo attendees
- Why It Is Needed: Demonstrate end-to-end orchestration + telemetry + external-call tracing + data curation pipeline
- Ubiquitous Language Notes:
  - “AppHost” = Aspire distributed application entry point
  - “OTLP” = OpenTelemetry Protocol
  - “Curate” = transform/clean/enrich and persist weather observations
- Governing Rules:
  - No implementation until the feature spec is approved.
  - No secrets committed; all secrets via environment variables.
- Security Concerns:
  - Datadog API key and any external API keys must be injected via env vars.
  - No authentication required for the demo UI.
  - Avoid exposing readiness endpoints beyond local demo context.

## Current Priorities

- Priority 1: Design Feature 002 Temperature Statistics (ZIP input, geocoding, SQL cache, Open-Meteo retrieval, temperature charts).
- Priority 2: Clarify date basis, ZIP-code scope, schema initialization, chart tooling, and archive request strategy.
- Priority 3: Preserve Feature 001 Aspire + Datadog logging behavior through the first weather workflow.

## Working Agreements

- Features require an approved feature spec before implementation.
- Context files must be updated as part of completed work.
