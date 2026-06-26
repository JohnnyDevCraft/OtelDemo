Theme Export
============

Name: Aurora
Project: OtelDemo
Generated at: 2026-06-26 01:58:04

Contents
- theme.input.css : Tailwind CSS v4 input file with colors and fonts
- README.md       : Export details and image manifest
- images/         : Active logo + all non-logo images

Using with Tailwind CSS v4
1) Install Tailwind v4: npm install -D tailwindcss@next
2) Reference theme.input.css as your entry (or @import it inside your app.css).
3) Run: npx tailwindcss -i ./theme.input.css -o ./public/theme.css --watch
4) Use CSS variables in your app: var(--color-primary-500), var(--color-text-light), etc.

Fonts
Include these font stylesheets in your <head>:
- https://fonts.googleapis.com/css2?family=Poppins:wght@400;600&display=swap
- https://fonts.googleapis.com/css2?family=Inter:wght@400;500&display=swap

Font mapping:
Heading: Poppins
Body:    Inter

Colors
Primary/Secondary/Tertiary each include 100-900 and muted variants.
Text tokens: --color-text-light, --color-text-dark.

Exported Images
| Name in system | Exported file name | File type | Usage |
| --- | --- | --- | --- |
| logo_concept_1 | logo_concept_1.png | PNG | Logo (Active) |

Images
Only the active logo is included for usage "logo".
All non-logo images are included.

Feedback
Public review link (if enabled): Not public