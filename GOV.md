# Governance

## Purpose

Define rules, approvals, and operational boundaries for the demo.

## Product Governance

- Who can use the system: Local users running the demo on their workstation
- Who can administer the system: Demo owner (Johnathon)
- Approval requirements: Feature specs must be approved before any code is written
- Business rules:
  - Demo should run with a single command (ideally `dotnet run --project <AppHost>`) after setup
  - UI must be single-page and unauthenticated
  - UI must display location map and all 4 required charts

## Security Governance

- Sensitive data concerns:
  - Datadog API key (if required) must be injected via env var, not committed
  - Weather API key (if required) must be injected via env var
- Authentication requirements: None for demo (local-only). Optional basic auth can be added later.
- Authorization requirements: Not required for initial demo
- Audit and logging expectations:
  - Ensure external API call telemetry includes request duration and error status
  - Ensure cache check, cache-hit/miss, SQL timing, and frontend event logs are included

## AI Governance

- What AI may do directly: draft context docs + feature specs + code proposals
- What AI must wait for: actual implementation until the feature spec is approved and explicit approval phrase is given

## Engineering Governance

- Branching model: Simple Branching
- Testing requirements: automated tests required for completed implementation phases
- Documentation requirements: update feature results.md after implementation

## Operational Governance

- Support or escalation notes:
  - If Datadog Agent OTLP ingestion fails, verify OTLP receiver ports and matching exporter endpoint

## Notes

Keep it small, demonstrable, and reliable.
