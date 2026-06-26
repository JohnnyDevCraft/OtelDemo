# OtelDemo

A DevCraft-mode demo project to showcase:

1) Microsoft Aspire (.NET) orchestration of one API project, one Angular UI, SQL Server, and Datadog Agent containers
2) OpenTelemetry instrumentation and exporting traces/metrics/logs via OTLP
3) Datadog Agent running in Docker, configured via a repository-mounted config folder with a persistent volume so all contributors share the same config
4) External Weather API call telemetry (spans/metrics/logs)
5) SQL Server persistence for “cataloging/curating” weather data
6) Simple Angular UI with a map + four historical charts
7) SQL cache-first behavior before invoking Open-Meteo
8) Open-Meteo historical request strategy (50-year lookbacks for temperature/rainfall)
9) Aspire Dashboard + Datadog log/trace/metric export from API services

## Status

Feature 001 is implemented:

- Aspire AppHost orchestrates WebApi, Angular, SQL Server, and Datadog Agent.
- WebApi targets `.NET 10`, uses minimal APIs, exposes Scalar docs, and includes a SQL connectivity endpoint.
- SQL Server is configured through Aspire with persistent local data.
- Datadog Agent uses repo-mounted configuration from `./config/datadog-agent`.
- Angular uses the project logo/theme for a coming-soon page.

## Run

1. Ensure Docker Desktop is running.
2. Copy `.env.example` to `.env` and set local values such as `DD_API_KEY`.
3. Run:

```bash
dotnet run --project OtelDemo.AppHost
```

The Aspire Dashboard URL is printed in the terminal.

## Local Configuration

- Real secrets belong in `.env`, which is ignored by git.
- `.env.example` documents only Feature 001 values.
- SQL credentials are managed by Aspire.
- The Datadog Agent image is `registry.datadoghq.com/agent:7`.
