# Feature Issues: Temperature Statistics

Use this file for post-implementation defect fixes or style adjustments needed before the feature is marked `Done`.

## Feature Reference

- Feature ID: 002
- Feature Name: Temperature Statistics
- Spec: [spec.md](./spec.md)
- Current Status: Approved

## Open Issues

_None currently._

## Resolved Issues

### ISSUE-002: EF Core migration does not create Feature 002 tables on startup

- Resolved Date: 2026-06-26
- Resolution: Added EF Core migration metadata so startup `MigrateAsync()` can discover the migration.
- Result Reference: [results.md](./results.md)

### ISSUE-001: Angular runtime API base URL cannot resolve WebApi endpoint

- Resolved Date: 2026-06-26
- Resolution: Added explicit WebApi `http` endpoint in AppHost.
- Result Reference: [results.md](./results.md)

## Issue Handling Rule

- Code changes for the same feature after implementation should be logged here first.
- During implementation for a logged issue, include the issue ID in every corresponding `results.md` entry.
