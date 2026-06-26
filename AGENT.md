# AGENT.md

## Project Context

- Active Mode: `DevCraft`
- Project Name: `OtelDemo`
- Primary Goal: Demo Microsoft Aspire (.NET) orchestration + OpenTelemetry instrumentation, exporting traces/metrics/logs to Datadog Agent (OTLP) and viewing telemetry in the Aspire dashboard; show telemetry around an external Weather API call; catalog/curate weather data into SQL Server via Docker containers orchestrated by Aspire.
- Current Status: In design/specification (no implementation yet)
- Branching Model: Simple Branching
- Master Branch: `master` (or `main`; set during repo init)

## Languages and Frameworks

- Languages: C# (.NET)
- Frameworks: ASP.NET Core, OpenTelemetry, Aspire (AppHost + services)
- UI: Angular (simple dashboard with charts)
- Data: SQL Server (Docker)

## Architecture

- Selected Architecture: Aspire distributed application (AppHost orchestrates services/containers)
- Supporting Architecture: OpenTelemetry SDK + instrumentation libraries; Datadog Agent as an OTLP receiver + Datadog exporter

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
  - Avoid exposing readiness endpoints beyond local demo context.

## Current Priorities

- Priority 1: Define the module boundaries and data model for weather ingestion + curation
- Priority 2: Define telemetry requirements (external API call spans, logging correlation, OTLP export)
- Priority 3: Define containerization + volume-based Datadog Agent config approach

## Working Agreements

- Features require an approved feature spec before implementation.
- Context files must be updated as part of completed work.
