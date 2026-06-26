# Feature Issues: Aspire Project Bootstrap and Infrastructure Bring-up

Use this file for any post-implementation defect fixes or style adjustments needed before the feature is marked `Done`.

## Feature Reference

- Feature ID: 001
- Feature Name: Aspire Project Bootstrap and Infrastructure Bring-up
- Spec: [spec.md](./spec.md)
- Current Status: Done

## Open Issues

### ISSUE-003: WebApi logs reach Aspire but not Datadog

- Raised Date: 2026-06-26
- Severity: Medium
- Type: Defect
- Area: Datadog Agent OTLP log ingestion
- Files:
  - `OtelDemo.AppHost/AppHost.cs`
  - `.env`
  - `.env.example`
  - `config/datadog-agent/datadog.yaml`
  - `features/001-CoreTelemetryAndCuratedWeatherDemo/results.md`
- Description: WebApi logs are visible in Aspire, but the same OTLP log signal is not appearing in Datadog.
- Expected Behavior: WebApi logs exported through OTLP should be accepted by the Datadog Agent and forwarded to Datadog.
- Why this is not new scope: This fixes the existing Feature 001 Datadog telemetry path.
- Suggested Fix: Enable Datadog Agent OTLP logs ingestion in addition to general log collection.
- Implementation Status: Resolved
- Resolved Date: 2026-06-26
- Resolution: Enabled `DD_OTLP_CONFIG_LOGS_ENABLED` and `otlp_config.logs.enabled`.
- Code Change Summary: AppHost now injects the Datadog OTLP logs flag; local env files document/set it; Datadog config maps the flag into `otlp_config.logs.enabled`.
- Why this change was made: Datadog OTLP logs ingestion is disabled by default unless explicitly enabled.
- Latest Investigation: Runtime validation confirmed the Datadog Agent has `DD_LOGS_ENABLED=true`, `DD_OTLP_CONFIG_LOGS_ENABLED=true`, OTLP gRPC listening on `4317`, and OTLP HTTP listening on `4318`. WebApi is configured with `OTELDEMO_DATADOG_OTLP_ENDPOINT=http://localhost:4317`. After repeated WebApi requests, Datadog Agent debug logs reported OTLP `log records:9`, `spans:6`, and metrics, while Logs Agent counters increased from `LogsProcessed: 5` / `LogsSent: 6` to `LogsProcessed: 14` / `LogsSent: 16`.
- Current Direction: The Agent is receiving OTLP data from WebApi and appears to be forwarding logs to Datadog successfully. Continue ISSUE-003 by checking Datadog-side visibility, search filters, service/env tags, indexing, and pipeline/account visibility rather than treating local agent ingestion as the primary suspect.
- Validation: Agent status showed API key valid, HTTPS connectivity to `agent-http-intake.logs.us5.datadoghq.com`, OTLP collector running, Logs Agent sending compressed logs to Datadog, and no invalid API key/authentication failures in the checked runtime window.
- Operator Confirmation: Logs are visible in Datadog.

### ISSUE-002: Datadog agent-data-plane fails TLS bootstrap in local container

- Raised Date: 2026-06-26
- Severity: Medium
- Type: Defect
- Area: Datadog Agent container configuration
- Files:
  - `OtelDemo.AppHost/AppHost.cs`
  - `config/datadog-agent/datadog.yaml`
  - `features/001-CoreTelemetryAndCuratedWeatherDemo/results.md`
- Description: Datadog Agent logs show `agent-data-plane` repeatedly failing with `Failed to initialize TLS subsystem` because native certificate store paths are missing inside the container.
- Expected Behavior: The local Datadog Agent should run cleanly for OTLP ingestion without noisy subprocess restart failures.
- Why this is not new scope: This fixes the existing Datadog Agent bootstrap configuration from Feature 001.
- Suggested Fix: Disable or bypass the failing optional data-plane path for the local demo if it is not required for OTLP ingestion.
- Implementation Status: Resolved
- Resolved Date: 2026-06-26
- Resolution: Mounted repo-backed certificate-store directories into the two missing paths expected by `agent-data-plane`.
- Code Change Summary: Added AppHost bind mounts for `/usr/local/share/ca-certificates` and `/etc/pki/tls/certs`, backed by `config/datadog-agent/cert-stores/empty`.
- Why this change was made: Keep the Datadog Agent container stable under the latest `agent:7` image while preserving repo-controlled local configuration.
- Validation: AppHost started successfully. Datadog Agent reported healthy. The checked Datadog log window no longer contained `Failed to initialize TLS subsystem`, `Failed to complete bootstrap phase`, `agent-data-plane exited with code 1`, invalid API key, or authentication failures. SQL connectivity still returned `connected: true`.

## Resolved Issues

### ISSUE-001: Datadog Agent rejects remote payloads when local API key is missing or placeholder

- Resolved Date: 2026-06-26
- Severity: Medium
- Type: Defect
- Area: Datadog Agent AppHost configuration
- Files:
  - `OtelDemo.AppHost/AppHost.cs`
  - `.env.example`
  - `config/datadog-agent/datadog.yaml`
  - `features/001-CoreTelemetryAndCuratedWeatherDemo/results.md`
- Description: Datadog Agent logs showed 401/403 responses from the US5 intake endpoints because AppHost supplied a placeholder API key when no real `DD_API_KEY` was available locally.
- Expected Behavior: Missing local Datadog credentials should be clearly degraded and should not silently attempt remote intake with a known placeholder key.
- Why this is not new scope: This fixes the already-approved Datadog degraded-mode behavior for Feature 001.
- Suggested Fix: Detect whether a real API key exists, keep the Agent bootable for local orchestration, and disable remote payload categories when the configured key is missing or placeholder.
- Implementation Status: Resolved
- Resolution: Added local API-key detection and explicit degraded-mode Datadog payload suppression.
- Code Change Summary: AppHost now derives Datadog remote mode from the local `DD_API_KEY`; `.env.example` documents payload toggles; `datadog.yaml` includes matching environment placeholders.
- Why this change was made: Prevent confusing remote 401/403 noise while preserving local AppHost resource startup.
- Validation: Local `.env` was configured with the provided Datadog test values. The Datadog Agent container reported healthy, exposed `DD_SITE=us5.datadoghq.com`, `DD_ENV=local`, a 32-character API key, and no recent 401/403 invalid-key lines were found in the checked logs.
- Result Reference: [results.md](./results.md)

## Issue Handling Rule

- Code changes for the same feature after implementation should be logged here first.
- During implementation for a logged issue, include the issue ID in every corresponding `results.md` entry.
