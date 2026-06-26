# DESIGN.md

## Purpose

Define repeatable UI element designs and layouts for the one-page historical weather dashboard.

## Design Principles

- UX priority rules: clarity over novelty; no hidden defaults
- Accessibility expectations: keyboard navigation; visible focus; adequate contrast
- Observability-first flow: every visible action should show request health and cache status

## Component Design Catalog

### Component: Dashboard Stat Card
- Intent: show one metric (current status, last updated timestamp, cache hit ratio, or year range)
- Where used: Weather dashboard page
- States: loading / empty / error / disabled
- Inputs: title, value, subtitle, status
- Outputs: none (display-only)
- Validation: N/A
- Accessibility: `aria-label` on container; sufficient contrast
- Styling hooks: use THEME primary/secondary

#### Layout & Composition
- Layout: 4 cards per row on desktop, 2 on medium, 1 on mobile

### Component: Chart Panel
- Intent: render a time-series line chart
- Where used: Weather dashboard
- States: loading / empty / error
- Inputs: labels, series values, unit label, tooltip formatter
- Outputs: none
- Accessibility: include an accessible fallback table or concise summary text
- Styling hooks: card + border

### Recommended chart stack (free)
- Chart.js + `ng2-charts` for Angular integration
- Line chart with point markers for missing years
- Shared X-axis labels by year and right-aligned tooltip

### Component: External Call + Cache Banner
- Intent: show cache/lookup and API-call status for current query
- Where used: top of dashboard
- States: cache-hit, cache-partial, external-fetch, failed

### Component: Map Panel
- Intent: show geocode result location from ZIP lookup
- Where used: top half of page after input
- States: loading / error / success
- Inputs: latitude, longitude, location name
- Accessibility: textual location fallback

### Component: Query Form
- Intent: collect ZIP code and trigger history request
- Inputs: zipCode (required), optional year (defaults current year)
- Validation: 5-digit US ZIP (front-end) with clear inline validation
- Submission: async submit with disabled button during request

## Page/Layout Conventions

- Single-page dashboard route: `/`
- Section ordering:
  1) Header and ZIP form
  2) External call + cache status banner
  3) Map panel with lat/long marker and location label
  4) Row 1 (two-line charts):
     - High temperature line chart for target date across up to 50 years
     - Low temperature line chart for target date across up to 50 years
  5) Row 2 (two-line charts):
     - Total rainfall for month across up to 50 years (inches)
     - Total rainfall for week-of-year across up to 50 years (inches)
  6) Optional summary and telemetry trace-id row

## Navigation & Routing Conventions

- No navigation complexity for this demo (single public page only)

## Notes / Decisions Log

- Use a single free charting approach (Chart.js) unless a different free dependency is already required.
- Keep layout responsive and mobile-friendly while preserving desktop chart density.
