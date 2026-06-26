# OtelDemo

A DevCraft-mode demo project to showcase:

1) Microsoft Aspire (.NET) orchestration of multiple services/containers
2) OpenTelemetry instrumentation and exporting traces/metrics/logs via OTLP
3) Datadog Agent running in Docker, configured via a repository folder mounted as a volume
4) External Weather API call telemetry (spans/metrics/logs)
5) SQL Server persistence for “cataloging/curating” weather data
6) Simple Angular UI with a couple of charts

Status: Design/specification only (no code implemented yet).
