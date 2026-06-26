# Feature 001: Aspire Project Bootstrap and Infrastructure Bring-up

## Type

Feature

## Feature Name

**Aspire Project Bootstrap and Infrastructure Bring-up**

## Status

 Done

## Work Item

- Work Item Source: N/A
- Work Item ID: N/A
- Work Item Title: N/A
- Work Item Summary: No external work item yet.

## Overview

Provision and run all runtime resources for the demo through a single Aspire AppHost entry point. This feature only covers project scaffolding and orchestration; no weather-ingestion or chart behavior is implemented here.

## Goals

- Create one runnable Aspire solution with `Aspire` AppHost and four components:
  - One ASP.NET Web API project (`.NET 10`) using minimal APIs
  - One SQL Server resource (Aspire-provisioned)
  - One Angular UI project
  - One Datadog Agent container resource
- Use a shared `ServiceDefaults` library for OpenTelemetry and health defaults.
- Enable Scalar UI in the Web API project.
- Wire dependency ordering so the UI waits for API and API waits for SQL.
- Configure Datadog Agent with repository-backed, persistent volume config mount.
- Verify one-command startup from AppHost.
- Use latest compatible package versions for Angular, Aspire, Scalar, and supporting packages at implementation time.
- Keep the Angular UI scoped to a branded coming-soon page for this feature.

## Non-Goals

- Weather/forecast feature implementation.
- Open-Meteo client implementation.
- Database schema and data domain model.
- Any authentication/authz implementation.
- Production hardening beyond bootstrap stability.

## Current State

No code projects exist yet; documentation and feature planning only.

## Target State

From repository root, a single command starts and shows a healthy distributed app containing:

- `OtelDemo.AppHost`
- `OtelDemo.WebApi` (`net10.0`)
- `OtelDemo.SqlServer` resource named `WeatherData`
- `OtelDemo.AngularApp`
- `datadog-agent` container with bound config directory

Required runtime graph and behavior:

- `WebApi` references SQL Server with `.WithReference(sqlServer).WaitFor(sqlServer)`.
- `AngularApp` references Web API with `.WithReference(webApi).WaitFor(webApi)`.
- SQL Server is provisioned as an Aspire container via Aspire SQL Server package.
- Datadog agent reads its OTLP settings from mounted repo config files.
- Scalar docs endpoint is visible for the API.

## Scope and Constraints

- Single-page app remains no-auth in this project.
- All credentials/configuration must come from environment variables.
- No code beyond feature scope until this feature is approved and completed.
- Project folders should live directly under the repository root.
- AppHost should own local service discovery and inject environment variables into services/resources.
- Commit `.env.example` with only Feature 001 placeholders; keep real `.env` local and ignored.
- Do not manage SQL Server password manually; Aspire should handle SQL Server credentials and connection wiring.
- Use `npm` for Angular package management.

## Clarification Decisions

- Runtime versions:
  - `.NET 10`
  - Latest Angular
  - Latest Aspire
  - Latest Scalar
  - Latest compatible versions for all other packages
- Angular project folder/name: `OtelDemo.AngularApp`.
- SQL Server data should persist across local runs using a persistent volume.
- Datadog Agent config mount path: `./config/datadog-agent`.
- Datadog Agent starter config should be committed and use shell-style environment references such as `${DD_API_KEY}`.
- Datadog Agent should start in degraded/local mode when `DD_API_KEY` is missing rather than blocking stack startup.
- Observability targets are Aspire Dashboard and Datadog only; no Azure telemetry for Feature 001.
- Child services should export telemetry directly to both Aspire Dashboard and Datadog from app-level configuration.
- AppHost telemetry/log export should not be configured.
- WebApi should include an exposed SQL connectivity endpoint for Scalar/API validation.
- SQL connectivity response shape:
  - `database`
  - `connected`
  - `serverVersion`
  - `checkedAtUtc`
- Feature 001 should include bootstrap-level verbose logs around startup, health/configuration visibility, and SQL connectivity.
- Primary run command: `dotnet run --project OtelDemo.AppHost`.
- Angular local configuration should come from AppHost/runtime injection; deployed applications should use Angular build-time environment files.
- Angular UI should use the style guide in `ThemeDesign/` and the existing project logo as-is.
- Angular UI should be a branded "Coming Soon" page with no health/status dashboard and no visible implementation details such as Aspire, SQL, or Datadog.

## Feature Requirements

### 0) Version and package policy

- Target `.NET 10`.
- Use latest available compatible versions for Angular, Aspire, Scalar, and other packages at implementation time.
- Use `npm` for Angular package management.

### 1) Aspire solution and host

- Create these projects:
  - `OtelDemo.AppHost`
  - `OtelDemo.ServiceDefaults`
  - `OtelDemo.WebApi`
  - `OtelDemo.AngularApp`
- Compose them in one solution.

### 2) SQL Server resource

- Configure SQL Server in AppHost with Aspire SQL Server resource.
- Name/alias the resource as `WeatherData`.
- Ensure Web API has a connection and startup dependency to this resource.
- Use an Aspire-managed persistent volume for local SQL Server data.
- Let Aspire manage SQL Server credentials and connection string wiring.

### 3) ASP.NET Web API project

- Target `net10.0`.
- Use minimal API template style.
- Include ServiceDefaults call during host setup.
- Add Scalar integration for OpenAPI docs.
- Ensure the API project depends on SQL resource via `WithReference` and waits for it.
- Expose a SQL connectivity endpoint through Scalar.
- The SQL connectivity endpoint should return structured JSON with database name, connection state, SQL Server version, and UTC check timestamp.
- Add bootstrap-level verbose logs for startup, health/configuration visibility, and SQL connectivity.

### 4) Angular app project

- Register as frontend with AppHost.
- Reference Web API with `WithReference(WebApi).WaitFor(WebApi)`.
- Create the Angular app under `OtelDemo.AngularApp`.
- Use `npm`.
- Local Angular runtime configuration should come from AppHost/runtime injection.
- Deployed Angular environments should use build-time Angular environment files.
- Implement only a branded "Coming Soon" page for Feature 001.
- Use `ThemeDesign/` guidance and the existing project logo as-is.
- Do not display health/status data or infrastructure implementation details in the Angular UI.

### 5) Datadog Agent container

- Add Datadog container resource to AppHost.
- Add volume mount from solution path to container config path.
- Ensure mount is persisted in repo conventions (not ephemeral).
- Configure OTLP endpoints/ports expected by API telemetry exporter in feature tasks.
- Use `./config/datadog-agent` as the repo-backed config mount path.
- Commit a starter Datadog Agent config file using shell-style environment placeholders like `${DD_API_KEY}`.
- Allow Datadog Agent to start in degraded/local mode when `DD_API_KEY` is missing.

### 6) Observability defaults

- Use `OtelDemo.ServiceDefaults` from API and Aspire host defaults for:
  - health checks
  - OpenTelemetry provider setup
  - exporter settings via OTLP environment
- No hard-coded export endpoints in code.
- Export child-service telemetry directly to both Aspire Dashboard and Datadog from app-level configuration.
- Do not configure AppHost telemetry/log export.
- Do not configure Azure telemetry for Feature 001.

### 7) Environment configuration

- AppHost should load local values from `.env`.
- Commit `.env.example` with only Feature 001 values.
- Ignore real `.env` values.
- AppHost should inject environment values into services/resources.

## User Stories

### Story 1: Infrastructure bootability

As an operator, I want to run one command and launch the full distributed stack.

- Happy path: AppHost launches all four major resources and all are healthy/ready.
- Edge cases: if SQL is delayed, API waits before accepting traffic.
- Failure: startup logs identify the blocked dependency and expected fix.

### Story 2: Deterministic configuration and telemetry baseline

As a developer, I want identical telemetry setup across checkouts.

- Happy path: Datadog Agent uses repo-mounted config.
- Failure: missing config path is logged clearly and does not silently fail.
- Happy path: app telemetry is exported to both Aspire Dashboard and Datadog.

### Story 3: API discoverability

As a developer, I want a working local API docs endpoint.

- Happy path: Scalar endpoint loads in AppHost runtime and lists endpoints.
- Failure: no Scalar route is surfaced as a test failure.

### Story 4: Branded coming-soon UI

As a viewer, I want the Angular app to show the project brand without exposing infrastructure details.

- Happy path: Angular displays a branded coming-soon page using the project logo and ThemeDesign guidance.
- Failure: Angular page displays implementation details or health/status content.

## Plan

### Phase 1: Composition foundation

- Create solution layout and projects.
- Add app host orchestration references and resources.
- Add `.env.example` and `.env` ignore support for Feature 001 values.

### Phase 2: Dependency wiring

- Add SQL Server and attach to API.
- Add Angular app reference to API.
- Add Datadog Agent resource and config mount.
- Add persistent SQL Server volume configuration.
- Add AppHost environment injection for child services/resources.

### Phase 3: Service defaults and docs tooling

- Add ServiceDefaults package wiring.
- Enable Scalar in API.
- Ensure OTLP-related env var names are declared and documented.
- Add direct app-level telemetry export to Aspire Dashboard and Datadog for child services.
- Add exposed SQL connectivity endpoint.
- Add bootstrap-level verbose logging.

### Phase 4: Branded Angular shell

- Create Angular app under `OtelDemo.AngularApp`.
- Apply ThemeDesign guidance and use the existing logo as-is.
- Implement a coming-soon page without health/status or infrastructure language.

### Final Phase: Validation

- One-command startup smoke check.
- Dashboard/run-state verification.
- Verify dependency order + service health.
- Verify Scalar endpoint and agent config mount.

## Tasks

### Phase 1

- [x] Create `OtelDemo.sln` and project folders for AppHost, ServiceDefaults, WebApi, and Angular app.
- [x] Add references between AppHost and each child project.
- [x] Add `.env.example` with only Feature 001 placeholders.
- [x] Ignore real `.env` files.

### Phase 2

- [x] Add SQL Server resource in AppHost and name it `WeatherData`.
- [x] Configure SQL Server with an Aspire-managed persistent data volume.
- [x] Register WebApi project:
  - `builder.AddProject<Projects.OtelDemo_WebApi>(...)`
  - `.WithReference(sqlServer, "WeatherData").WaitFor(sqlServer)`
- [x] Register Angular app and set dependency:
  - `.WithReference(webApi).WaitFor(webApi)`
- [x] Add Datadog Agent container with config volume mount from repo.
- [x] Create `./config/datadog-agent` with starter config using shell-style environment placeholders.
- [x] Configure Datadog startup so missing `DD_API_KEY` does not block the whole stack.
- [x] Load `.env` values in AppHost and inject them into child services/resources.

### Phase 3

- [x] Add Scalar/OpenAPI docs setup in WebApi.
- [x] Add ServiceDefaults package and apply default registration in WebApi host.
- [x] Add README run notes for OTLP environment variables and config path expectations.
- [x] Add exposed SQL connectivity endpoint returning `database`, `connected`, `serverVersion`, and `checkedAtUtc`.
- [x] Add bootstrap-level verbose logs around startup, configuration visibility, and SQL connectivity.
- [x] Configure WebApi telemetry export to both Aspire Dashboard and Datadog at app level.
- [x] Ensure AppHost telemetry/log export is not configured.

### Phase 4

- [x] Create Angular app under `OtelDemo.AngularApp` using `npm`.
- [x] Configure local runtime settings from AppHost injection.
- [x] Prepare Angular build-time environment files for deployed applications.
- [x] Implement a branded coming-soon page using `ThemeDesign/` and the existing logo as-is.
- [x] Avoid health/status UI and infrastructure language in the Angular page.

### Final Validation

- [x] AppHost starts all services with one command.
- [x] SQL starts before WebApi is ready.
- [x] Angular waits on WebApi.
- [x] Datadog Agent starts with mounted config volume.
- [x] Scalar UI loads from running API host.
- [x] SQL connectivity endpoint returns successful structured JSON.
- [x] Angular coming-soon page renders with the logo and ThemeDesign styling.
- [x] App telemetry reaches Aspire Dashboard and Datadog.

## Acceptance Criteria

- [x] A developer can run from the repository root with a single AppHost command.
- [x] Resources start in Aspire: Web API, SQL (`WeatherData`), Angular app, Datadog Agent.
- [x] Dependency policy is enforced: API waits on SQL, UI waits on API.
- [x] Datadog config is loaded from repo-mounted persistent storage in container.
- [x] Scalar endpoint for API docs is available.
- [x] No secrets committed; config is environment-driven.
- [x] `.env.example` includes only Feature 001 values and `.env` is ignored.
- [x] SQL data persists across local restarts.
- [x] WebApi exposes SQL connectivity through Scalar.
- [x] Angular displays only a branded coming-soon page.
- [x] WebApi telemetry exports to both Aspire Dashboard and Datadog.
- [x] No Azure telemetry is configured for Feature 001.
