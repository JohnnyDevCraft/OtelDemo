# DESIGN.md

## Purpose

Define repeatable UI element designs and layouts.

## Design Principles

- UX priority rules: clarity over novelty; calm over clutter
- Accessibility expectations: keyboard navigation; visible focus; adequate contrast

## Component Design Catalog

### Component: Dashboard Stat Card
- Intent: show one metric (e.g., Avg Temp today)
- Where used: Weather dashboard page
- States: loading / empty / error / disabled
- Inputs: title, value, subtitle, status
- Outputs: none (display-only)
- Validation: N/A
- Accessibility: aria-label on container; ensure text contrast
- Styling hooks: use THEME primary/secondary

#### Layout & Composition
- Layout: 2-3 cards per row on desktop; 1 per row on mobile

### Component: Chart Panel
- Intent: render a small time-series chart
- Where used: Weather dashboard
- States: loading / empty / error
- Inputs: series data (label/value points)
- Outputs: none
- Accessibility: include an accessible fallback table or descriptive summary
- Styling hooks: card + border

### Component: External Call Trace Banner (demo aid)
- Intent: show last external Weather API call duration + status (from an API response)
- Where used: near charts
- States: success / failure

## Form Patterns

### Input (Location)
- Label + helper text rules
- Minimal required field for initial demo

## Page/Layout Conventions

- Single-page dashboard route: `/`
- Section ordering:
  1) Header (app name)
  2) External call status banner
  3) Stat cards
  4) Chart panel

## Navigation & Routing Conventions

- No navigation complexity for the first demo

## Notes / Decisions Log

- Decide chart library later (Chart.js, ngx-charts, etc.) during feature spec.
